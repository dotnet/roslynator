// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator.CSharp.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnnecessaryNullForgivingOperatorAnalyzer : BaseDiagnosticAnalyzer
{
    private static readonly MetadataName System_Diagnostics_CodeAnalysis_MaybeNullWhenAttribute = MetadataName.Parse("System.Diagnostics.CodeAnalysis.MaybeNullWhenAttribute");
    private static readonly MetadataName System_Diagnostics_CodeAnalysis_NotNullIfNotNullAttribute = MetadataName.Parse("System.Diagnostics.CodeAnalysis.NotNullIfNotNullAttribute");
    private static readonly MetadataName System_Diagnostics_CodeAnalysis_NotNullWhenAttribute = MetadataName.Parse("System.Diagnostics.CodeAnalysis.NotNullWhenAttribute");

    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.UnnecessaryNullForgivingOperator);

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterSyntaxNodeAction(f => AnalyzeSuppressNullableWarningExpression(f), SyntaxKind.SuppressNullableWarningExpression);
    }

    private static void AnalyzeSuppressNullableWarningExpression(SyntaxNodeAnalysisContext context)
    {
        var suppressExpression = (PostfixUnaryExpressionSyntax)context.Node;

        if (TryAnalyzeKnownPatterns(context, suppressExpression))
            return;

        if (IsOperandNotNull(suppressExpression, context.SemanticModel, context.CancellationToken))
            context.ReportDiagnostic(DiagnosticRules.UnnecessaryNullForgivingOperator, suppressExpression.OperatorToken);
    }

    /// <summary>
    /// Returns true if the expression matches a known pattern, i.e. it was either reported or deliberately skipped.
    /// </summary>
    private static bool TryAnalyzeKnownPatterns(SyntaxNodeAnalysisContext context, PostfixUnaryExpressionSyntax suppressExpression)
    {
        SyntaxNode node = suppressExpression.WalkUpParentheses().Parent;

        if (node is ArgumentSyntax argument)
        {
            IParameterSymbol parameterSymbol = context.SemanticModel.DetermineParameter(
                argument,
                cancellationToken: context.CancellationToken);

            if (parameterSymbol?.Type.IsErrorType() == false
                && parameterSymbol.Type.IsReferenceType
                && parameterSymbol.Type.NullableAnnotation == NullableAnnotation.Annotated)
            {
                foreach (AttributeData attribute in parameterSymbol.GetAttributes())
                {
                    INamedTypeSymbol attributeClass = attribute.AttributeClass;

                    if (attributeClass.HasMetadataName(System_Diagnostics_CodeAnalysis_MaybeNullWhenAttribute)
                        || attributeClass.HasMetadataName(System_Diagnostics_CodeAnalysis_NotNullIfNotNullAttribute)
                        || attributeClass.HasMetadataName(System_Diagnostics_CodeAnalysis_NotNullWhenAttribute))
                    {
                        return true;
                    }
                }

                // '!' also affects the nullability of the return value so it is unnecessary only if the argument is not null
                if (parameterSymbol.ContainingSymbol is IMethodSymbol methodSymbol
                    && methodSymbol.ReducedFromOrSelf().GetReturnTypeAttributes().Any(f => f.AttributeClass.HasMetadataName(System_Diagnostics_CodeAnalysis_NotNullIfNotNullAttribute)))
                {
                    return false;
                }

                context.ReportDiagnostic(DiagnosticRules.UnnecessaryNullForgivingOperator, suppressExpression.OperatorToken);
                return true;
            }
        }
        else if (node.IsKind(SyntaxKind.EqualsValueClause))
        {
            if (suppressExpression.Operand.WalkDownParentheses().IsKind(
                SyntaxKind.NullLiteralExpression,
                SyntaxKind.DefaultLiteralExpression,
                SyntaxKind.DefaultExpression))
            {
                SyntaxNode parent = node.Parent;

                if (parent.IsKind(SyntaxKind.PropertyDeclaration))
                {
                    var property = (PropertyDeclarationSyntax)node.Parent;

                    if (IsNullableReferenceType(context, property.Type))
                    {
                        context.ReportDiagnostic(DiagnosticRules.UnnecessaryNullForgivingOperator, node);
                        return true;
                    }
                }
                else if (parent.IsKind(SyntaxKind.VariableDeclarator))
                {
                    SyntaxDebug.Assert(
                        parent.IsParentKind(SyntaxKind.VariableDeclaration)
                            && parent.Parent.IsParentKind(SyntaxKind.FieldDeclaration, SyntaxKind.EventFieldDeclaration, SyntaxKind.LocalDeclarationStatement),
                        parent);

                    if (parent.IsParentKind(SyntaxKind.VariableDeclaration)
                        && parent.Parent.IsParentKind(SyntaxKind.FieldDeclaration, SyntaxKind.EventFieldDeclaration, SyntaxKind.LocalDeclarationStatement))
                    {
                        var variableDeclaration = (VariableDeclarationSyntax)parent.Parent;

                        if (IsNullableReferenceType(context, variableDeclaration.Type))
                        {
                            if (parent.Parent.IsParentKind(SyntaxKind.FieldDeclaration))
                            {
                                context.ReportDiagnostic(DiagnosticRules.UnnecessaryNullForgivingOperator, node);
                            }
                            else
                            {
                                context.ReportDiagnostic(DiagnosticRules.UnnecessaryNullForgivingOperator, suppressExpression.OperatorToken);
                            }

                            return true;
                        }
                    }
                }
            }
        }

        return false;

        static bool IsNullableReferenceType(SyntaxNodeAnalysisContext context, TypeSyntax type)
        {
            if (!type.IsKind(SyntaxKind.NullableType))
                return false;

            ITypeSymbol typeSymbol = context.SemanticModel.GetTypeSymbol(type, context.CancellationToken);

            return !typeSymbol.IsErrorType()
                && typeSymbol.IsReferenceType;
        }
    }

    private static bool IsOperandNotNull(
        PostfixUnaryExpressionSyntax suppressExpression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ExpressionSyntax operand = suppressExpression.Operand;
        ExpressionSyntax expression = suppressExpression.WalkUpParentheses();

        bool isReceiver = IsReceiver(expression, semanticModel, cancellationToken);

        // Other positions are not analyzed because '!' may be necessary even if the operand is not null, e.g. 'switch (x!) { case null: }'
        if (!isReceiver && !IsValue(expression))
            return false;

        // Removing '!' changes the type of stackalloc to a pointer. Binding of a switch expression throws an exception in Roslyn 3.8.
        if (operand.WalkDownParentheses().IsKind(
            SyntaxKind.StackAllocArrayCreationExpression,
            SyntaxKind.ImplicitStackAllocArrayCreationExpression,
            SyntaxKind.SwitchExpression)
            // Flow state is NotNull even for 'p is string s ? s : null'
            || operand.DescendantNodes().Any(f => f is VariableDesignationSyntax { Parent: PatternSyntax })
            || IsPartOfConditionalAccess(operand)
            || IsFlowStateUnreliable(expression)
            || semanticModel.GetConversion(expression, cancellationToken).IsUserDefined)
        {
            return false;
        }

        // GetTypeInfo returns the state after the suppression (NotNull even for 'null!') so the operand has to be bound without '!'
        TypeInfo typeInfo = semanticModel.GetSpeculativeTypeInfo(
            suppressExpression.SpanStart,
            operand.WithoutTrivia(),
            SpeculativeBindingOption.BindAsExpression);

        if (typeInfo.Nullability.FlowState != NullableFlowState.NotNull)
            return false;

        if (isReceiver
            || operand.IsKind(SyntaxKind.ImplicitObjectCreationExpression))
        {
            return true;
        }

        // '!' also suppresses warnings about nested nullability, e.g. conversion from List<string?> to List<string>
        if (!CanHaveNestedNullability(typeInfo.Type)
            && !CanHaveNestedNullability(semanticModel.GetTypeInfo(expression, cancellationToken).ConvertedType))
        {
            return true;
        }

        return typeInfo.Type is not null
            && expression.IsParentKind(SyntaxKind.ReturnStatement, SyntaxKind.ArrowExpressionClause)
            && semanticModel.GetEnclosingSymbol(expression.SpanStart, cancellationToken) is IMethodSymbol { MethodKind: not MethodKind.AnonymousFunction, IsAsync: false } methodSymbol
            && IsOrInheritsFrom(typeInfo.Type, methodSymbol.ReturnType);
    }

    private static bool IsReceiver(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        switch (expression.Parent)
        {
            case ElementAccessExpressionSyntax:
                return true;
            case MemberAccessExpressionSyntax memberAccess:
                // Receiver of an extension member is converted to the type of a parameter.
                // Containing type of a member declared in an extension block has no name (same as anonymous type).
                return semanticModel.GetSymbolInfo(memberAccess, cancellationToken).Symbol is { IsStatic: false } symbol
                    && symbol is not IMethodSymbol { ReducedFrom: not null }
                    && symbol.ContainingType is not { Name: "", IsAnonymousType: false };
            default:
                return false;
        }
    }

    private static bool IsValue(ExpressionSyntax expression)
    {
        switch (expression.Parent)
        {
            case ArgumentSyntax argument:
                return argument.RefKindKeyword.IsKind(SyntaxKind.None)
                    && argument.Parent is BaseArgumentListSyntax;
            case AssignmentExpressionSyntax assignment:
                return assignment.Right == expression
                    && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression);
            case ReturnStatementSyntax:
            case ArrowExpressionClauseSyntax:
            case EqualsValueClauseSyntax:
            case AnonymousFunctionExpressionSyntax:
                return true;
            default:
                return false;
        }
    }

    // '.P' in 'x?.P!' cannot be bound without 'x?' (semantic model throws an exception)
    private static bool IsPartOfConditionalAccess(ExpressionSyntax operand)
    {
        return operand
            .DescendantNodesAndSelf()
            .Any(f => f.IsKind(SyntaxKind.MemberBindingExpression, SyntaxKind.ElementBindingExpression)
                && !f.Ancestors().Any(g => g.IsKind(SyntaxKind.ConditionalAccessExpression) && operand.Span.Contains(g.Span)));
    }

    // Semantic model may return the state after the expression was evaluated,
    // e.g. 'x' in 'await x!.M()' is already considered as not null because it was dereferenced.
    private static bool IsFlowStateUnreliable(ExpressionSyntax expression)
    {
        SyntaxToken firstToken = expression.WalkDownParentheses().GetFirstToken();

        foreach (SyntaxNode node in expression.Ancestors())
        {
            switch (node)
            {
                case AssignmentExpressionSyntax assignment:
                    // Compound assignment is affected only in versions of Roslyn older than 5.0
                    if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                        || assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax)
                    {
                        return true;
                    }

                    break;
                case AwaitExpressionSyntax awaitExpression:
                    if (StartsWithFirstToken(awaitExpression.Expression))
                        return true;

                    break;
#if ROSLYN_4_7
                case SpreadElementSyntax spreadElement:
                    if (StartsWithFirstToken(spreadElement.Expression))
                        return true;

                    break;
#endif
                case WhenClauseSyntax { Parent: CasePatternSwitchLabelSyntax }:
                    return true;
                case CommonForEachStatementSyntax forEachStatement:
                    return StartsWithFirstToken(forEachStatement.Expression)
                        && (forEachStatement.IsKind(SyntaxKind.ForEachVariableStatement)
                            || forEachStatement.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword));
                case StatementSyntax:
                case MemberDeclarationSyntax:
                    return false;
            }
        }

        return false;

        bool StartsWithFirstToken(ExpressionSyntax value)
        {
            SyntaxToken token = value.GetFirstToken();

            while (token.IsKind(SyntaxKind.OpenParenToken)
                && token.SpanStart < firstToken.SpanStart)
            {
                token = token.GetNextToken();
            }

            return token == firstToken;
        }
    }

    private static bool CanHaveNestedNullability(ITypeSymbol typeSymbol)
    {
        return typeSymbol switch
        {
            IArrayTypeSymbol arrayType => !arrayType.ElementType.IsValueType || CanHaveNestedNullability(arrayType.ElementType),
            INamedTypeSymbol namedType => namedType.IsAnonymousType
                || namedType.TypeArguments.Any(f => !f.IsValueType || CanHaveNestedNullability(f))
                || (namedType.ContainingType is not null && CanHaveNestedNullability(namedType.ContainingType)),
            ITypeParameterSymbol => false,
            _ => true,
        };
    }

    private static bool IsOrInheritsFrom(ITypeSymbol typeSymbol, ITypeSymbol baseType)
    {
        for (ITypeSymbol type = typeSymbol; type is not null; type = type.BaseType)
        {
            if (IsMatch(type))
                return true;
        }

        return typeSymbol.AllInterfaces.Any(f => IsMatch(f));

        bool IsMatch(ITypeSymbol type)
        {
            return SymbolEqualityComparer.IncludeNullability.Equals(
                type.WithNullableAnnotation(NullableAnnotation.None),
                baseType.WithNullableAnnotation(NullableAnnotation.None));
        }
    }
}
