// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Roslynator.CSharp.Analysis;

// Nullable flow analysis reports 'not null' also for values it knows nothing about (code without nullable annotations,
// values suppressed with '!', array elements, fields of default(struct) etc.). For this reason the analyzer reports
// only those operands whose origin is known: parameters, members and locals with a non-null initializer
// and calls of methods that are annotated as returning a non-null value.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnnecessaryNullCoalescingAnalyzer : BaseDiagnosticAnalyzer
{
    // var b = a; var c = b; ...
    private const int MaxLocalDepth = 5;

    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.UnnecessaryNullCoalescing);

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterCompilationStartAction(startContext =>
        {
            if (((CSharpCompilation)startContext.Compilation).LanguageVersion < LanguageVersion.CSharp8)
                return;

            startContext.RegisterSyntaxNodeAction(f => AnalyzeCoalesceExpression(f), SyntaxKind.CoalesceExpression);
            startContext.RegisterSyntaxNodeAction(f => AnalyzeCoalesceAssignmentExpression(f), SyntaxKind.CoalesceAssignmentExpression);
        });
    }

    private static void AnalyzeCoalesceExpression(SyntaxNodeAnalysisContext context)
    {
        var coalesceExpression = (BinaryExpressionSyntax)context.Node;

        if (!IsUnnecessary(coalesceExpression, context.SemanticModel, context.CancellationToken))
            return;

        // the whole right side of the outer expression is going to be removed
        ExpressionSyntax coalesced = coalesceExpression.WalkUpParentheses();

        if (coalesced.Parent is BinaryExpressionSyntax outerCoalesce
            && outerCoalesce.IsKind(SyntaxKind.CoalesceExpression)
            && outerCoalesce.Right == coalesced
            && IsUnnecessary(outerCoalesce, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        ReportDiagnostic(context, coalesceExpression.OperatorToken, coalesceExpression.Right);
    }

    private static void AnalyzeCoalesceAssignmentExpression(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (assignment.SpanContainsDirectives())
            return;

        if (assignment.Left.IsMissing || assignment.Right.IsMissing)
            return;

        if (!HasNoSideEffect(assignment.Left))
            return;

        if (!IsNeverNull(assignment.Left, context.SemanticModel, context.CancellationToken))
            return;

        ReportDiagnostic(context, assignment.OperatorToken, assignment.Right);
    }

    private static bool IsUnnecessary(
        BinaryExpressionSyntax coalesceExpression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ExpressionSyntax left = coalesceExpression.Left;
        ExpressionSyntax right = coalesceExpression.Right;

        return !coalesceExpression.SpanContainsDirectives()
            && !left.IsMissing
            && !right.IsMissing
            && !IsThrowGuard(right)
            && IsNeverNull(left, semanticModel, cancellationToken)
            // 'string ?? object' is 'object'
            && SymbolEqualityComparer.Default.Equals(
                semanticModel.GetTypeInfo(left, cancellationToken).Type,
                semanticModel.GetTypeInfo(coalesceExpression, cancellationToken).Type)
            // reported by RCS1143
            && !SimplifyCoalesceExpressionAnalyzer.IsFixable(coalesceExpression, semanticModel, cancellationToken)
            // query provider can translate the expression, e.g. to SQL
            && !coalesceExpression.IsInExpressionTree(semanticModel, cancellationToken);
    }

    // x ?? throw new ArgumentNullException(nameof(x))
    private static bool IsThrowGuard(ExpressionSyntax right)
    {
        ExpressionSyntax expression = right.WalkDownParentheses();

        while (expression.IsKind(SyntaxKind.CoalesceExpression))
            expression = ((BinaryExpressionSyntax)expression).Right.WalkDownParentheses();

        return expression.IsKind(SyntaxKind.ThrowExpression);
    }

    private static bool HasNoSideEffect(ExpressionSyntax expression)
    {
        expression = expression.WalkDownParentheses();

        while (expression is MemberAccessExpressionSyntax memberAccess)
            expression = memberAccess.Expression.WalkDownParentheses();

        return expression is SimpleNameSyntax
            or InstanceExpressionSyntax
            or AliasQualifiedNameSyntax
            or PredefinedTypeSyntax;
    }

    private static bool IsNeverNull(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        int localDepth = 0)
    {
        expression = expression.WalkDownParentheses();

        if (expression is not (IdentifierNameSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax))
            return false;

        if ((semanticModel.GetNullableContext(expression.SpanStart) & NullableContext.AnnotationsEnabled) == 0)
            return false;

        TypeInfo typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);

        if (typeInfo.Nullability.FlowState != NullableFlowState.NotNull)
            return false;

        if (typeInfo.Type?.IsReferenceType != true
            || typeInfo.Type.TypeKind is TypeKind.Error or TypeKind.Dynamic)
        {
            return false;
        }

        return semanticModel.GetSymbol(expression, cancellationToken) switch
        {
            IParameterSymbol parameter => IsNeverNullParameter(parameter, expression, cancellationToken),
            ILocalSymbol local => IsNeverNullLocal(local, expression, semanticModel, localDepth, cancellationToken),
            IMethodSymbol method => expression is InvocationExpressionSyntax && ReturnsNotNull(method),
            IFieldSymbol field => IsInitializedMember(field, field.NullableAnnotation, cancellationToken),
            IPropertySymbol property => IsInitializedMember(property, property.NullableAnnotation, cancellationToken),
            _ => false,
        };
    }

    private static bool IsNeverNullParameter(
        IParameterSymbol parameter,
        ExpressionSyntax expression,
        CancellationToken cancellationToken)
    {
        if (parameter.RefKind != RefKind.None
            || parameter.NullableAnnotation == NullableAnnotation.None)
        {
            return false;
        }

        // string x = null!
        if (parameter.NullableAnnotation == NullableAnnotation.NotAnnotated
            && parameter.HasExplicitDefaultValue
            && parameter.ExplicitDefaultValue is null)
        {
            return false;
        }

        // type of a lambda parameter is usually inferred, e.g. from an array
        if (parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction })
            return false;

        SyntaxNode scope;

        if (parameter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is ParameterSyntax parameterSyntax)
        {
            scope = parameterSyntax.Parent?.Parent;

            // parameter of a primary constructor can be assigned in another part of the type and it is null in default(struct)
            if (scope is TypeDeclarationSyntax typeDeclaration
                && (typeDeclaration.Modifiers.Contains(SyntaxKind.PartialKeyword)
                    || parameter.ContainingType?.IsValueType == true))
            {
                return false;
            }
        }
        else
        {
            // 'value' in a setter
            scope = expression.FirstAncestor<AccessorDeclarationSyntax>();
        }

        if (scope is null)
            return false;

        return !IsReassigned(parameter.Name, scope, expression, parameter.NullableAnnotation);
    }

    private static bool IsNeverNullLocal(
        ILocalSymbol local,
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        int depth,
        CancellationToken cancellationToken)
    {
        if (depth == MaxLocalDepth
            || local.RefKind != RefKind.None)
        {
            return false;
        }

        // 'foreach', 'out', deconstruction and pattern variables do not have a declarator
        if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: { } value } declarator)
            return false;

        if (!IsNeverNullInitializer(value.WalkDownParentheses())
            && !IsNeverNull(value, semanticModel, cancellationToken, depth + 1))
        {
            return false;
        }

        if (semanticModel.GetConversion(value, cancellationToken).IsUserDefined)
            return false;

        // statement that contains the declaration
        SyntaxNode scope = declarator.Parent?.Parent;

        if (scope is LocalDeclarationStatementSyntax)
            scope = scope.Parent;

        if (scope is GlobalStatementSyntax)
            scope = scope.Parent;

        // the initial value is not null so '??=' never changes it
        return scope is not null
            && !IsReassigned(local.Name, scope, expression, NullableAnnotation.NotAnnotated);
    }

    private static bool ReturnsNotNull(IMethodSymbol method)
    {
        // nullability of a type argument can be inferred from code without nullable annotations
        return method.MethodKind is MethodKind.Ordinary or MethodKind.ReducedExtension or MethodKind.LocalFunction
            && !method.IsGenericMethod
            && method.OriginalDefinition.ReturnNullableAnnotation == NullableAnnotation.NotAnnotated
            && method.OriginalDefinition.ReturnType.TypeKind != TypeKind.TypeParameter;
    }

    private static bool IsReassigned(string name, SyntaxNode scope, ExpressionSyntax analyzedExpression, NullableAnnotation annotation)
    {
        foreach (SyntaxNode node in scope.DescendantNodes())
        {
            if (node is IdentifierNameSyntax identifierName
                && identifierName.Identifier.ValueText == name
                && IsWritten(identifierName, analyzedExpression, annotation))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWritten(IdentifierNameSyntax identifierName, ExpressionSyntax analyzedExpression, NullableAnnotation annotation)
    {
        ExpressionSyntax expression = identifierName.WalkUpParentheses();

        switch (expression.Parent)
        {
            case AssignmentExpressionSyntax assignment:
            {
                if (assignment.Left != expression)
                    return false;

                // '??=' does not change a value that is never null
                return !assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression)
                    || (annotation != NullableAnnotation.NotAnnotated && identifierName != analyzedExpression);
            }
            case RefExpressionSyntax:
            {
                return true;
            }
            case PrefixUnaryExpressionSyntax prefixUnary:
            {
                return prefixUnary.IsKind(SyntaxKind.AddressOfExpression);
            }
            case ArgumentSyntax argument:
            {
                if (argument.RefOrOutKeyword.IsKind(SyntaxKind.RefKeyword, SyntaxKind.OutKeyword))
                    return true;

                // (x, y) = ...
                SyntaxNode node = argument;

                while (node.Parent is TupleExpressionSyntax or ArgumentSyntax)
                    node = node.Parent;

                return node is TupleExpressionSyntax
                    && ((node.Parent is AssignmentExpressionSyntax assignment && assignment.Left == node)
                        || (node.Parent is ForEachVariableStatementSyntax forEachVariable && forEachVariable.Variable == node));
            }
            default:
            {
                return false;
            }
        }
    }

    private static bool IsInitializedMember(ISymbol symbol, NullableAnnotation annotation, CancellationToken cancellationToken)
    {
        if (annotation != NullableAnnotation.NotAnnotated)
            return false;

        // initializer is not executed for default(struct)
        if (!symbol.IsStatic
            && symbol.ContainingType?.TypeKind != TypeKind.Class)
        {
            return false;
        }

        EqualsValueClauseSyntax initializer = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) switch
        {
            VariableDeclaratorSyntax declarator => declarator.Initializer,
            PropertyDeclarationSyntax property => property.Initializer,
            _ => null,
        };

        return initializer is not null
            && IsNeverNullInitializer(initializer.Value.WalkDownParentheses());
    }

    // Initializer can be in another syntax tree so it is examined only syntactically.
    private static bool IsNeverNullInitializer(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case BaseObjectCreationExpressionSyntax:
            case ArrayCreationExpressionSyntax:
            case ImplicitArrayCreationExpressionSyntax:
            case InterpolatedStringExpressionSyntax:
            case TypeOfExpressionSyntax:
            case AnonymousFunctionExpressionSyntax:
#if ROSLYN_4_7
            case CollectionExpressionSyntax:
#endif
                return true;
            case LiteralExpressionSyntax:
                return expression.IsKind(SyntaxKind.StringLiteralExpression);
            // string.Empty, ImmutableList<T>.Empty
            case MemberAccessExpressionSyntax memberAccess:
                return memberAccess.Name.Identifier.ValueText == "Empty";
            // Array.Empty<T>(), Enumerable.Empty<T>()
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: GenericNameSyntax genericName } }:
                return genericName.Identifier.ValueText == "Empty";
            default:
                return false;
        }
    }

    private static void ReportDiagnostic(SyntaxNodeAnalysisContext context, SyntaxToken operatorToken, ExpressionSyntax right)
    {
        DiagnosticHelpers.ReportDiagnostic(
            context,
            DiagnosticRules.UnnecessaryNullCoalescing,
            Location.Create(context.Node.SyntaxTree, TextSpan.FromBounds(operatorToken.SpanStart, right.Span.End)));
    }
}
