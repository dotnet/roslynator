// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Roslynator.CSharp;
using Roslynator.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using static Roslynator.CSharp.CSharpFactory;

namespace Roslynator.CodeAnalysis.CSharp;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UseIsKindInsteadOfKindComparisonCodeFixProvider))]
[Shared]
public sealed class UseIsKindInsteadOfKindComparisonCodeFixProvider : BaseCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get { return ImmutableArray.Create(CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison); }
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode root = await context.GetSyntaxRootAsync().ConfigureAwait(false);

        if (!TryFindFirstAncestorOrSelf(root, context.Span, out BinaryExpressionSyntax binaryExpression))
            return;

        Document document = context.Document;
        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction = CodeAction.Create(
            "Call 'IsKind' instead of comparing 'Kind'",
            ct => RefactorAsync(document, binaryExpression, ct),
            GetEquivalenceKey(diagnostic));

        context.RegisterCodeFix(codeAction, diagnostic);
    }

    private static async Task<Document> RefactorAsync(
        Document document,
        BinaryExpressionSyntax binaryExpression,
        CancellationToken cancellationToken)
    {
        SemanticModel semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        IsKindExpressionInfo info = IsKindExpressionInfo.Create(
            binaryExpression,
            semanticModel,
            syntaxNodeExtensionOnly: false,
            cancellationToken: cancellationToken);

        ExpressionSyntax newExpression = SimpleMemberInvocationExpression(
            info.Expression.WithoutTrivia(),
            IdentifierName("IsKind"),
            Argument(info.KindExpression.WithoutTrivia()));

        if (info.Style is IsKindExpressionStyle.NotKind or IsKindExpressionStyle.NotKindConditional)
            newExpression = LogicalNotExpression(newExpression);

        ExpressionSyntax expression = binaryExpression.WalkUpParentheses();

        newExpression = newExpression
            .WithTriviaFrom(expression)
            .Parenthesize()
            .WithFormatterAnnotation();

        return await document.ReplaceNodeAsync(expression, newExpression, cancellationToken).ConfigureAwait(false);
    }
}
