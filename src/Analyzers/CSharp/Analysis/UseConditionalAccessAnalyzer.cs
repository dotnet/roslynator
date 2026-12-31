// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CSharp.Syntax;

namespace Roslynator.CSharp.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UseConditionalAccessAnalyzer : BaseDiagnosticAnalyzer
{
    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.UseConditionalAccess);

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterCompilationStartAction(startContext =>
        {
            if (((CSharpCompilation)startContext.Compilation).LanguageVersion < LanguageVersion.CSharp6)
                return;

            startContext.RegisterSyntaxNodeAction(f => AnalyzeIfStatement(f), SyntaxKind.IfStatement);
            startContext.RegisterSyntaxNodeAction(f => AnalyzeBinaryExpression(f), SyntaxKind.LogicalAndExpression);
            startContext.RegisterSyntaxNodeAction(f => AnalyzeBinaryExpression(f), SyntaxKind.LogicalOrExpression);
        });
    }

    private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context)
    {
        var ifStatement = (IfStatementSyntax)context.Node;

        if (!ifStatement.IsSimpleIf())
            return;

        if (ifStatement.ContainsDiagnostics)
            return;

        if (ifStatement.SpanContainsDirectives())
            return;

        NullCheckExpressionInfo nullCheck = SyntaxInfo.NullCheckExpressionInfo(
            ifStatement.Condition,
            allowedStyles: NullCheckStyles.NotEqualsToNull | NullCheckStyles.IsNotNull);

        ExpressionSyntax expression = nullCheck.Expression;

        if (expression is null)
            return;

        SimpleMemberInvocationStatementInfo invocationInfo = SyntaxInfo.SimpleMemberInvocationStatementInfo(ifStatement.SingleNonBlockStatementOrDefault());

        if (!invocationInfo.Success)
            return;

        ExpressionSyntax expression2 = invocationInfo.Expression;

        if (expression2 is null)
            return;

        ITypeSymbol typeSymbol = context.SemanticModel.GetTypeSymbol(expression);

        if (typeSymbol is null)
            return;

        if (typeSymbol.IsNullableType())
        {
            if (!expression2.IsKind(SyntaxKind.SimpleMemberAccessExpression))
                return;

            var memberAccess = (MemberAccessExpressionSyntax)expression2;

            if (memberAccess.Name is not IdentifierNameSyntax identifierName)
                return;

            if (!string.Equals(identifierName.Identifier.ValueText, "Value", StringComparison.Ordinal))
                return;

            expression2 = memberAccess.Expression;
        }

        if (!CSharpFactory.AreEquivalent(expression, expression2))
            return;

        if (!IsBuiltInNullCheck(nullCheck, typeSymbol, context.SemanticModel, context.CancellationToken))
            return;

        if (ifStatement.IsInExpressionTree(context.SemanticModel, context.CancellationToken))
            return;

        DiagnosticHelpers.ReportDiagnostic(context, DiagnosticRules.UseConditionalAccess, ifStatement);
    }

    private static void AnalyzeBinaryExpression(SyntaxNodeAnalysisContext context)
    {
        var binaryExpression = (BinaryExpressionSyntax)context.Node;

        if (binaryExpression.ContainsDiagnostics)
            return;

        SyntaxKind kind = binaryExpression.Kind();

        if (binaryExpression.WalkUpParentheses().IsParentKind(kind))
            return;

        if (binaryExpression.IsInExpressionTree(context.SemanticModel, context.CancellationToken))
            return;

        (ExpressionSyntax left, ExpressionSyntax right) = GetFixableExpressions(binaryExpression, kind, context.SemanticModel, context.CancellationToken);

        if (left is null)
            return;

        if (context.GetConfigOptions().AvoidNegativeBooleanComparison()
            && WillBeConvertedToNegativeBooleanComparison(binaryExpression, right))
        {
            return;
        }

        ISymbol operatorSymbol = context.SemanticModel.GetSymbol(binaryExpression, context.CancellationToken);

        if (operatorSymbol?.Name == WellKnownMemberNames.BitwiseOrOperatorName)
        {
            INamedTypeSymbol containingType = operatorSymbol.ContainingType;

            if (containingType.SpecialType != SpecialType.System_Boolean
                && !ExistsImplicitConversionToBoolean(containingType))
            {
                return;
            }
        }

        DiagnosticHelpers.ReportDiagnostic(
            context,
            DiagnosticRules.UseConditionalAccess,
            Location.Create(binaryExpression.SyntaxTree, TextSpan.FromBounds(left.SpanStart, right.Span.End)));

        static bool ExistsImplicitConversionToBoolean(INamedTypeSymbol typeSymbol)
        {
            foreach (ISymbol member in typeSymbol.GetMembers(WellKnownMemberNames.ImplicitConversionName))
            {
                if (member.Kind == SymbolKind.Method)
                {
                    var methodSymbol = (IMethodSymbol)member;

                    if (methodSymbol.ReturnType.SpecialType == SpecialType.System_Boolean)
                        return true;
                }
            }

            return false;
        }
    }

    private static bool IsFixable(
        ExpressionSyntax left,
        ExpressionSyntax right,
        SyntaxKind binaryExpressionKind,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        NullCheckStyles allowedStyles = (binaryExpressionKind == SyntaxKind.LogicalAndExpression)
            ? (NullCheckStyles.NotEqualsToNull | NullCheckStyles.IsNotNull)
            : (NullCheckStyles.EqualsToNull | NullCheckStyles.IsNull);

        NullCheckExpressionInfo nullCheck = SyntaxInfo.NullCheckExpressionInfo(left, semanticModel, allowedStyles: allowedStyles, cancellationToken: cancellationToken);

        ExpressionSyntax expression = nullCheck.Expression;

        if (expression is null)
            return false;

        ITypeSymbol typeSymbol = semanticModel.GetTypeSymbol(expression, cancellationToken);

        if (typeSymbol is null)
            return false;

        if (!typeSymbol.IsReferenceTypeOrNullableType())
            return false;

        if (right is null)
            return false;

        if (!ValidateRightExpression(right, binaryExpressionKind, semanticModel, cancellationToken))
            return false;

        if (CSharpUtility.ContainsOutArgumentWithLocalOrParameter(right, semanticModel, cancellationToken))
            return false;

        ExpressionSyntax e = FindExpressionThatCanBeConditionallyAccessed(expression, right, isNullable: !typeSymbol.IsReferenceType, semanticModel, cancellationToken);

        return e is not null
            && IsBuiltInNullCheck(nullCheck, typeSymbol, semanticModel, cancellationToken);
    }

    private static bool IsBuiltInNullCheck(
        NullCheckExpressionInfo nullCheck,
        ITypeSymbol typeSymbol,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (nullCheck.NullCheckExpression is not BinaryExpressionSyntax comparison)
            return true;

        return typeSymbol.TypeKind != TypeKind.Dynamic
            && semanticModel.GetSymbol(comparison, cancellationToken) is IMethodSymbol operatorSymbol
            && (operatorSymbol.MethodKind == MethodKind.BuiltinOperator
#if ROSLYN_4_0
                // A record can declare other overloads, such as '==(R, string)' or '==(R<T>, R<string>)', and these can be selected for 'x != null'
                || (operatorSymbol.ContainingType is { IsRecord: true, IsReferenceType: true }
                    && operatorSymbol.OriginalDefinition.Parameters.All(f => SymbolEqualityComparer.Default.Equals(f.Type, f.ContainingType)))
#endif
                || IsLifted(operatorSymbol))
            && !semanticModel.GetConversion(comparison.Left, cancellationToken).IsUserDefined
            && !semanticModel.GetConversion(comparison.Right, cancellationToken).IsUserDefined;

        // A lifted operator is not called when an operand is null, so 'x != null' is the same as 'x.HasValue'
        bool IsLifted(IMethodSymbol operatorSymbol)
        {
            return typeSymbol.IsNullableType()
                && operatorSymbol.Parameters.All(f => f.Type.IsValueType && !f.Type.IsNullableType());
        }
    }

    internal static ExpressionSyntax FindExpressionThatCanBeConditionallyAccessed(
        ExpressionSyntax expressionToFind,
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken = default)
    {
        return FindExpressionThatCanBeConditionallyAccessed(
            expressionToFind: expressionToFind,
            expression: expression,
            isNullable: false,
            semanticModel: semanticModel,
            cancellationToken: cancellationToken);
    }

    internal static ExpressionSyntax FindExpressionThatCanBeConditionallyAccessed(
        ExpressionSyntax expressionToFind,
        ExpressionSyntax expression,
        bool isNullable,
        SemanticModel semanticModel,
        CancellationToken cancellationToken = default)
    {
        if (expression.IsKind(SyntaxKind.LogicalNotExpression))
            expression = ((PrefixUnaryExpressionSyntax)expression).Operand;

        SyntaxKind kind = expressionToFind.Kind();

        SyntaxToken firstToken = expression.GetFirstToken();

        int start = firstToken.SpanStart;

        SyntaxNode node = firstToken.Parent;

        while (node?.SpanStart == start)
        {
            if (kind == node.Kind()
                && node.IsParentKind(SyntaxKind.SimpleMemberAccessExpression, SyntaxKind.ElementAccessExpression)
                && semanticModel.GetTypeSymbol(node.Parent, cancellationToken)?.Kind != SymbolKind.PointerType
                && CSharpFactory.AreEquivalent(expressionToFind, node))
            {
                if (!isNullable)
                    return (ExpressionSyntax)node;

                if (node.IsParentKind(SyntaxKind.SimpleMemberAccessExpression)
                    && (((MemberAccessExpressionSyntax)node.Parent).Name is IdentifierNameSyntax identifierName)
                    && string.Equals(identifierName.Identifier.ValueText, "Value", StringComparison.Ordinal)
                    && node.Parent.IsParentKind(SyntaxKind.SimpleMemberAccessExpression, SyntaxKind.ElementAccessExpression))
                {
                    return (ExpressionSyntax)node.Parent;
                }

                return null;
            }

            node = node.Parent;
        }

        return null;
    }

    private static bool ValidateRightExpression(
        ExpressionSyntax expression,
        SyntaxKind binaryExpressionKind,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (binaryExpressionKind == SyntaxKind.LogicalAndExpression)
        {
            switch (expression.Kind())
            {
                case SyntaxKind.LessThanExpression:
                case SyntaxKind.GreaterThanExpression:
                case SyntaxKind.LessThanOrEqualExpression:
                case SyntaxKind.GreaterThanOrEqualExpression:
                case SyntaxKind.EqualsExpression:
                {
                    ITypeSymbol leftTypeSymbol = semanticModel.GetTypeSymbol(((BinaryExpressionSyntax)expression).Left, cancellationToken);

                    // GetTypeSymbol returns null for a null literal. IsErrorType() treats null as false,
                    // so the null check has to be here: IsValueType below would throw.
                    if (leftTypeSymbol?.IsErrorType() != false)
                        return false;

                    if (leftTypeSymbol.IsValueType && !CSharpFacts.IsPredefinedType(leftTypeSymbol.SpecialType))
                    {
                        // If the LHS is a ValueTypes then making the expression conditional would change the type of the expression
                        // and hence we would call a different overload (a valid overload may not exists)
                        return false;
                    }

                    expression = ((BinaryExpressionSyntax)expression)
                        .Right?
                        .WalkDownParentheses();

                    if (expression is null)
                        return false;

                    Optional<object> optional = semanticModel.GetConstantValue(expression, cancellationToken);

                    return optional.HasValue
                        && optional.Value is not null;
                }
                case SyntaxKind.NotEqualsExpression:
                {
                    return ((BinaryExpressionSyntax)expression)
                        .Right?
                        .WalkDownParentheses()
                        .Kind() == SyntaxKind.NullLiteralExpression;
                }
                case SyntaxKind.IsPatternExpression:
                {
                    var isPatternExpression = (IsPatternExpressionSyntax)expression;

                    PatternSyntax pattern = isPatternExpression.Pattern;

                    if (pattern is ConstantPatternSyntax constantPattern)
                    {
                        return !constantPattern.Expression.WalkDownParentheses().IsKind(SyntaxKind.NullLiteralExpression);
                    }
                    else if (pattern.IsKind(SyntaxKind.NotPattern))
                    {
                        pattern = ((UnaryPatternSyntax)pattern).Pattern;

                        // x != null && x.P is not T;
                        if (pattern is ConstantPatternSyntax constantPattern2)
                            return constantPattern2.Expression.WalkDownParentheses().IsKind(SyntaxKind.NullLiteralExpression);
                    }
                    else if (pattern.IsKind(SyntaxKind.AndPattern))
                    {
                        return false;
                    }

                    return true;
                }
                case SyntaxKind.SimpleMemberAccessExpression:
                case SyntaxKind.InvocationExpression:
                case SyntaxKind.ElementAccessExpression:
                case SyntaxKind.LogicalNotExpression:
                case SyntaxKind.IsExpression:
                case SyntaxKind.AsExpression:
                {
                    return true;
                }
                default:
                {
                    return false;
                }
            }
        }
        else if (binaryExpressionKind == SyntaxKind.LogicalOrExpression)
        {
            switch (expression.Kind())
            {
                case SyntaxKind.SimpleMemberAccessExpression:
                case SyntaxKind.InvocationExpression:
                case SyntaxKind.ElementAccessExpression:
                case SyntaxKind.LogicalNotExpression:
                    return true;
                default:
                    return false;
            }
        }

        Debug.Fail(binaryExpressionKind.ToString());

        return false;
    }

    internal static (ExpressionSyntax left, ExpressionSyntax right) GetFixableExpressions(
        BinaryExpressionSyntax binaryExpression,
        SyntaxKind kind,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ExpressionSyntax e = binaryExpression;

        ExpressionSyntax left;
        ExpressionSyntax right = null;

        while (true)
        {
            ExpressionSyntax last = GetLastChild(e);

            if (last is not null)
            {
                e = last;
            }
            else
            {
                while (e != binaryExpression
                    && IsFirstChild(e))
                {
                    e = (ExpressionSyntax)e.Parent;
                }

                if (e == binaryExpression)
                    break;

                e = GetPreviousSibling(e);
            }

            if (!e.IsKind(kind, SyntaxKind.ParenthesizedExpression))
            {
                if (right is null)
                {
                    right = e;
                }
                else
                {
                    left = e;

                    if (!binaryExpression.ContainsDirectives(TextSpan.FromBounds(left.SpanStart, right.Span.End))
                        && IsFixable(left, right, kind, semanticModel, cancellationToken))
                    {
                        return (left, right);
                    }

                    right = left;
                }
            }
        }

        return default;

        ExpressionSyntax GetLastChild(SyntaxNode node)
        {
            SyntaxKind kind2 = node.Kind();

            if (kind2 == kind)
                return ((BinaryExpressionSyntax)node).Right;

            if (kind2 == SyntaxKind.ParenthesizedExpression)
                return ((ParenthesizedExpressionSyntax)node).Expression;

            return null;
        }

        ExpressionSyntax GetPreviousSibling(SyntaxNode node)
        {
            SyntaxNode parent = node.Parent;

            if (parent.IsKind(kind))
            {
                var logicalAnd = (BinaryExpressionSyntax)parent;

                if (logicalAnd.Right == node)
                    return logicalAnd.Left;
            }

            return null;
        }

        bool IsFirstChild(SyntaxNode node)
        {
            SyntaxNode parent = node.Parent;

            if (parent.IsKind(kind))
                return ((BinaryExpressionSyntax)parent).Left == node;

            return true;
        }
    }

    private static bool WillBeConvertedToNegativeBooleanComparison(ExpressionSyntax binaryExpression, ExpressionSyntax rightExpression)
    {
        switch (rightExpression.Kind())
        {
            case SyntaxKind.LogicalOrExpression:
            case SyntaxKind.LogicalAndExpression:
            case SyntaxKind.BitwiseOrExpression:
            case SyntaxKind.BitwiseAndExpression:
            case SyntaxKind.ExclusiveOrExpression:
            case SyntaxKind.EqualsExpression:
            case SyntaxKind.NotEqualsExpression:
            case SyntaxKind.LessThanExpression:
            case SyntaxKind.LessThanOrEqualExpression:
            case SyntaxKind.GreaterThanExpression:
            case SyntaxKind.GreaterThanOrEqualExpression:
            case SyntaxKind.IsExpression:
            case SyntaxKind.AsExpression:
            case SyntaxKind.IsPatternExpression:
            {
                return false;
            }
            default:
            {
                return binaryExpression.IsKind(SyntaxKind.LogicalOrExpression);
            }
        }
    }
}
