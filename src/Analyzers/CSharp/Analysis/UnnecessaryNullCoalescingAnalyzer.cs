// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Roslynator.CSharp.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnnecessaryNullCoalescingAnalyzer : BaseDiagnosticAnalyzer
{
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

        if (coalesceExpression.SpanContainsDirectives())
            return;

        ExpressionSyntax left = coalesceExpression.Left;
        ExpressionSyntax right = coalesceExpression.Right;

        if (left?.IsMissing != false || right?.IsMissing != false)
            return;

        if (!IsNullableAnnotationsEnabled(context))
            return;

        // 'x ?? throw ...' is a deliberate runtime guard
        if (IsThrowGuard(right))
            return;

        ExpressionSyntax coalesced = coalesceExpression.WalkUpParentheses();

        if (coalesced.Parent is BinaryExpressionSyntax outerCoalesce
            && outerCoalesce.IsKind(SyntaxKind.CoalesceExpression)
            && outerCoalesce.Right == coalesced
            && IsNeverNullReference(outerCoalesce.Left, context.SemanticModel, context.CancellationToken))
        {
            return;
        }

        if (!IsUnnecessaryNullCoalescingLeft(left, context.SemanticModel, context.CancellationToken))
            return;

        ReportDiagnostic(context, coalesceExpression.SyntaxTree, coalesceExpression.OperatorToken, right);
    }

    private static void AnalyzeCoalesceAssignmentExpression(SyntaxNodeAnalysisContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;

        if (assignment.SpanContainsDirectives())
            return;

        ExpressionSyntax left = assignment.Left;
        ExpressionSyntax right = assignment.Right;

        if (left?.IsMissing != false || right?.IsMissing != false)
            return;

        if (!IsNullableAnnotationsEnabled(context))
            return;

        if (!IsUnnecessaryNullCoalescingLeft(left, context.SemanticModel, context.CancellationToken))
            return;

        ReportDiagnostic(context, assignment.SyntaxTree, assignment.OperatorToken, right);
    }

    private static bool IsNullableAnnotationsEnabled(SyntaxNodeAnalysisContext context)
    {
        return (context.SemanticModel.GetNullableContext(context.Node.SpanStart) & NullableContext.AnnotationsEnabled) != 0;
    }

    private static bool IsUnnecessaryNullCoalescingLeft(
        ExpressionSyntax left,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ExpressionSyntax walkedLeft = left.WalkDownParentheses();

        if (IsHandledBySimplifyCoalesceExpression(walkedLeft, semanticModel, cancellationToken))
            return false;

        return IsNeverNullReference(left, semanticModel, cancellationToken);
    }

    private static bool IsThrowGuard(ExpressionSyntax right)
    {
        ExpressionSyntax expression = right.WalkDownParentheses();

        while (expression.IsKind(SyntaxKind.CoalesceExpression))
            expression = ((BinaryExpressionSyntax)expression).Right.WalkDownParentheses();

        return expression.IsKind(SyntaxKind.ThrowExpression);
    }

    private static bool IsNeverNullReference(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return HasNotNullReferenceFlow(expression, semanticModel, cancellationToken)
            && !IsUnverified(expression, semanticModel, new HashSet<ISymbol>(SymbolEqualityComparer.Default), cancellationToken);
    }

    private static bool HasNotNullReferenceFlow(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        TypeInfo typeInfo = semanticModel.GetTypeInfo(expression, cancellationToken);

        if (typeInfo.Nullability.FlowState != NullableFlowState.NotNull)
            return false;

        ITypeSymbol type = typeInfo.Type;

        return type?.IsErrorType() == false
            && type.IsReferenceType;
    }

    /// <summary>
    /// Flow analysis reports 'not null' also for values it knows nothing about: values that come from code without nullable annotations,
    /// values whose warning is suppressed with '!' and array elements.
    /// </summary>
    private static bool IsUnverified(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        HashSet<ISymbol> visitedLocals,
        CancellationToken cancellationToken)
    {
        expression = expression.WalkDownParentheses();

        switch (expression)
        {
            case PostfixUnaryExpressionSyntax postfixUnary:
                return postfixUnary.IsKind(SyntaxKind.SuppressNullableWarningExpression);
            case CastExpressionSyntax cast:
                return IsUnverified(cast.Expression, semanticModel, visitedLocals, cancellationToken);
            case AssignmentExpressionSyntax assignment:
                return IsUnverified(assignment.Right, semanticModel, visitedLocals, cancellationToken);
            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression):
                return IsUnverified(binary.Right, semanticModel, visitedLocals, cancellationToken);
            case ConditionalExpressionSyntax conditional:
                return IsUnverified(conditional.WhenTrue, semanticModel, visitedLocals, cancellationToken)
                    || IsUnverified(conditional.WhenFalse, semanticModel, visitedLocals, cancellationToken);
            case AwaitExpressionSyntax awaitExpression:
                return semanticModel.GetAwaitExpressionInfo(awaitExpression).GetResultMethod?.ReturnNullableAnnotation == NullableAnnotation.None;
            case IdentifierNameSyntax:
            case MemberAccessExpressionSyntax:
            case InvocationExpressionSyntax:
            case ElementAccessExpressionSyntax:
                break;
            default:
                return false;
        }

        switch (semanticModel.GetSymbol(expression, cancellationToken))
        {
            case null:
                // elements of a new array are null regardless of the element type
                return expression is ElementAccessExpressionSyntax elementAccess
                    && semanticModel.GetTypeInfo(elementAccess.Expression, cancellationToken).Type is IArrayTypeSymbol;
            case IMethodSymbol method:
                return method.ReturnNullableAnnotation == NullableAnnotation.None;
            case IFieldSymbol field:
                return field.NullableAnnotation == NullableAnnotation.None
                    || HasSuppressedInitializer(field, cancellationToken);
            case IPropertySymbol property:
                return property.NullableAnnotation == NullableAnnotation.None
                    || HasSuppressedInitializer(property, cancellationToken);
            case IEventSymbol @event:
                return @event.NullableAnnotation == NullableAnnotation.None;
            case IParameterSymbol parameter:
                return parameter.NullableAnnotation == NullableAnnotation.None
                    || IsAssignedUnverifiedValue(parameter, expression, semanticModel, visitedLocals, cancellationToken);
            case ILocalSymbol local:
                return local.NullableAnnotation == NullableAnnotation.None
                    || IsAssignedUnverifiedValue(local, expression, semanticModel, visitedLocals, cancellationToken);
            default:
                return false;
        }
    }

    // string _value = null!;
    private static bool HasSuppressedInitializer(ISymbol symbol, CancellationToken cancellationToken)
    {
        foreach (SyntaxReference syntaxReference in symbol.DeclaringSyntaxReferences)
        {
            EqualsValueClauseSyntax initializer = syntaxReference.GetSyntax(cancellationToken) switch
            {
                VariableDeclaratorSyntax declarator => declarator.Initializer,
                PropertyDeclarationSyntax property => property.Initializer,
                _ => null,
            };

            if (initializer?.Value.WalkDownParentheses().IsKind(SyntaxKind.SuppressNullableWarningExpression) == true)
                return true;
        }

        return false;
    }

    private static bool IsAssignedUnverifiedValue(
        ISymbol localOrParameter,
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        HashSet<ISymbol> visitedLocals,
        CancellationToken cancellationToken)
    {
        if (!visitedLocals.Add(localOrParameter))
            return false;

        SyntaxNode scope = expression.FirstAncestor<MemberDeclarationSyntax>();

        if (scope is null or GlobalStatementSyntax)
            scope = expression.SyntaxTree.GetRoot(cancellationToken);

        foreach (SyntaxNode node in scope.DescendantNodes())
        {
            switch (node)
            {
                case VariableDeclaratorSyntax { Initializer: not null } declarator:
                {
                    if (IsDeclared(declarator, declarator.Identifier)
                        && IsUnverified(declarator.Initializer.Value, semanticModel, visitedLocals, cancellationToken))
                    {
                        return true;
                    }

                    break;
                }
                case ForEachStatementSyntax forEach:
                {
                    if (IsDeclared(forEach, forEach.Identifier)
                        && (semanticModel.GetTypeInfo(forEach.Expression, cancellationToken).Type is IArrayTypeSymbol
                            || semanticModel.GetForEachStatementInfo(forEach).ElementType?.NullableAnnotation == NullableAnnotation.None))
                    {
                        return true;
                    }

                    break;
                }
                case AssignmentExpressionSyntax assignment:
                {
                    if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression, SyntaxKind.CoalesceAssignmentExpression)
                        && !assignment.Span.Contains(expression.Span)
                        && IsReference(assignment.Left)
                        && IsUnverified(assignment.Right, semanticModel, visitedLocals, cancellationToken))
                    {
                        return true;
                    }

                    break;
                }
                case ArgumentSyntax argument:
                {
                    if (argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword, SyntaxKind.RefKeyword)
                        && IsOutOrRefTarget(argument.Expression)
                        && semanticModel.DetermineParameter(argument, cancellationToken: cancellationToken)?.NullableAnnotation == NullableAnnotation.None)
                    {
                        return true;
                    }

                    break;
                }
            }
        }

        return false;

        bool IsDeclared(SyntaxNode declaration, SyntaxToken identifier)
        {
            return identifier.ValueText == localOrParameter.Name
                && SymbolEqualityComparer.Default.Equals(semanticModel.GetDeclaredSymbol(declaration, cancellationToken), localOrParameter);
        }

        bool IsReference(ExpressionSyntax target)
        {
            return target.WalkDownParentheses() is IdentifierNameSyntax identifierName
                && identifierName.Identifier.ValueText == localOrParameter.Name
                && SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbol(identifierName, cancellationToken), localOrParameter);
        }

        bool IsOutOrRefTarget(ExpressionSyntax target)
        {
            return (target is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax designation })
                ? IsDeclared(designation, designation.Identifier)
                : IsReference(target);
        }
    }

    private static bool IsHandledBySimplifyCoalesceExpression(
        ExpressionSyntax left,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        switch (left.Kind())
        {
            case SyntaxKind.ObjectCreationExpression:
            case SyntaxKind.AnonymousObjectCreationExpression:
            case SyntaxKind.ArrayCreationExpression:
            case SyntaxKind.ImplicitArrayCreationExpression:
            case SyntaxKind.InterpolatedStringExpression:
            case SyntaxKind.ThisExpression:
            case SyntaxKind.StringLiteralExpression:
            case SyntaxKind.TypeOfExpression:
                return true;
        }

        Optional<object> optional = semanticModel.GetConstantValue(left, cancellationToken);

        return optional.HasValue
            && optional.Value is not null;
    }

    private static void ReportDiagnostic(
        SyntaxNodeAnalysisContext context,
        SyntaxTree syntaxTree,
        SyntaxToken operatorToken,
        ExpressionSyntax right)
    {
        DiagnosticHelpers.ReportDiagnostic(
            context,
            DiagnosticRules.UnnecessaryNullCoalescing,
            Location.Create(syntaxTree, TextSpan.FromBounds(operatorToken.SpanStart, right.Span.End)));
    }
}
