// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Roslynator.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnnecessaryNullCoalescingCodeFixProvider))]
[Shared]
public sealed class UnnecessaryNullCoalescingCodeFixProvider : BaseCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get { return ImmutableArray.Create(DiagnosticIdentifiers.UnnecessaryNullCoalescing); }
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode root = await context.GetSyntaxRootAsync().ConfigureAwait(false);

        if (!TryFindFirstAncestorOrSelf(
            root,
            context.Span,
            out SyntaxNode node,
            predicate: f => f.IsKind(SyntaxKind.CoalesceExpression, SyntaxKind.CoalesceAssignmentExpression)))
        {
            return;
        }

        Diagnostic diagnostic = context.Diagnostics[0];
        Document document = context.Document;

        if (node is AssignmentExpressionSyntax assignment
            && !assignment.IsParentKind(SyntaxKind.ExpressionStatement))
        {
            SemanticModel semanticModel = await context.GetSemanticModelAsync().ConfigureAwait(false);

            if (!IsValueUsed(assignment, semanticModel, context.CancellationToken))
                return;
        }

        CodeAction codeAction = CodeAction.Create(
            "Remove unnecessary null coalescing",
            ct => RefactorAsync(document, node, ct),
            GetEquivalenceKey(diagnostic));

        context.RegisterCodeFix(codeAction, diagnostic);
    }

    // '??=' in 'void M() => x ??= y' or in 'for (; ; x ??= y)' cannot be replaced with 'x'
    private static bool IsValueUsed(
        AssignmentExpressionSyntax assignment,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        ISymbol symbol;

        switch (assignment.Parent)
        {
            case ForStatementSyntax:
                return false;
            case AnonymousFunctionExpressionSyntax anonymousFunction:
                symbol = semanticModel.GetSymbol(anonymousFunction, cancellationToken);
                break;
            case ArrowExpressionClauseSyntax arrowExpressionClause:
                symbol = semanticModel.GetDeclaredSymbol(arrowExpressionClause.Parent, cancellationToken);
                break;
            default:
                return true;
        }

        return symbol is not IMethodSymbol methodSymbol
            || (!methodSymbol.ReturnsVoid
                && !(methodSymbol.IsAsync && methodSymbol.ReturnType is INamedTypeSymbol { Arity: 0 }));
    }

    private static Task<Document> RefactorAsync(Document document, SyntaxNode node, CancellationToken cancellationToken)
    {
        switch (node)
        {
            case BinaryExpressionSyntax coalesceExpression:
                return ReplaceWithLeftAsync(document, coalesceExpression, coalesceExpression.Left, coalesceExpression.OperatorToken, coalesceExpression.Right, cancellationToken);
            case AssignmentExpressionSyntax { Parent: ExpressionStatementSyntax expressionStatement }:
                return RemoveStatementAsync(document, expressionStatement, cancellationToken);
            default:
                var assignment = (AssignmentExpressionSyntax)node;
                return ReplaceWithLeftAsync(document, assignment, assignment.Left, assignment.OperatorToken, assignment.Right, cancellationToken);
        }
    }

    private static Task<Document> RemoveStatementAsync(
        Document document,
        ExpressionStatementSyntax expressionStatement,
        CancellationToken cancellationToken)
    {
        if (expressionStatement.IsParentKind(SyntaxKind.GlobalStatement))
            return document.RemoveNodeAsync(expressionStatement.Parent, SyntaxRefactorings.GetRemoveOptions(expressionStatement.Parent), cancellationToken);

        if (expressionStatement.IsParentKind(SyntaxKind.LabeledStatement))
        {
            return document.ReplaceNodeAsync(
                expressionStatement,
                EmptyStatement().WithTriviaFrom(expressionStatement),
                cancellationToken);
        }

        if (expressionStatement.IsEmbedded())
        {
            return document.ReplaceNodeAsync(
                expressionStatement,
                Block().WithTriviaFrom(expressionStatement).WithFormatterAnnotation(),
                cancellationToken);
        }

        return document.RemoveStatementAsync(expressionStatement, cancellationToken);
    }

    private static Task<Document> ReplaceWithLeftAsync(
        Document document,
        ExpressionSyntax expression,
        ExpressionSyntax left,
        SyntaxToken operatorToken,
        ExpressionSyntax right,
        CancellationToken cancellationToken)
    {
        IEnumerable<SyntaxTrivia> trailingTrivia = expression
            .DescendantTrivia(TextSpan.FromBounds(left.Span.End, right.FullSpan.End))
            .Where(f => !f.IsWhitespaceTrivia() || !operatorToken.TrailingTrivia.Contains(f));

        if (trailingTrivia.All(f => f.IsWhitespaceOrEndOfLineTrivia()))
            trailingTrivia = right.GetTrailingTrivia();

        // left is an identifier or a member access so parentheses are not necessary
        // and '(x)(y)' would be parsed as a cast
        ExpressionSyntax oldNode = expression.WalkUpParentheses();
        ExpressionSyntax newNode = left.WalkDownParentheses();

        if (oldNode == expression)
        {
            newNode = newNode
                .WithLeadingTrivia(expression.GetLeadingTrivia())
                .WithTrailingTrivia(trailingTrivia);
        }
        else
        {
            newNode = newNode
                .WithLeadingTrivia(oldNode.GetLeadingTrivia().AddRange(expression.GetLeadingTrivia()))
                .WithTrailingTrivia(trailingTrivia.Concat(oldNode.GetTrailingTrivia()));
        }

        return document.ReplaceNodeAsync(oldNode, newNode.WithFormatterAnnotation(), cancellationToken);
    }
}
