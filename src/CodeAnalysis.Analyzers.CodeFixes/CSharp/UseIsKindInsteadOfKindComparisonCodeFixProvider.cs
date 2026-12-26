// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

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

        ExpressionSyntax expression = binaryExpression.WalkUpParentheses();

        ExpressionSyntax receiver = GetReceiver(binaryExpression, info, out SyntaxToken dotToken, out TextSpan receiverSpan);

        ExpressionSyntax kindExpression = info.KindExpression
            .WithoutTrivia()
            .WithLeadingTrivia(GetComments(expression, receiverSpan, info.KindExpression.Span));

        ExpressionSyntax newExpression = InvocationExpression(
            MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                receiver.WithoutLeadingTrivia(),
                Token(dotToken.LeadingTrivia, SyntaxKind.DotToken, dotToken.TrailingTrivia),
                IdentifierName("IsKind")),
            ArgumentList(
                Token(default, SyntaxKind.OpenParenToken, default),
                SingletonSeparatedList(Argument(kindExpression)),
                Token(default, SyntaxKind.CloseParenToken, default)));

        if (info.Style is IsKindExpressionStyle.NotKind or IsKindExpressionStyle.NotKindConditional)
            newExpression = LogicalNotExpression(newExpression);

        newExpression = newExpression
            .WithTriviaFrom(expression)
            .Parenthesize()
            .WithFormatterAnnotation();

        return await document.ReplaceNodeAsync(expression, newExpression, cancellationToken).ConfigureAwait(false);
    }

    // Receiver is taken from the syntax (and not from IsKindExpressionInfo) to preserve line break before '.Kind()'
    private static ExpressionSyntax GetReceiver(
        BinaryExpressionSyntax binaryExpression,
        IsKindExpressionInfo info,
        out SyntaxToken dotToken,
        out TextSpan receiverSpan)
    {
        ExpressionSyntax left = binaryExpression.Left.WalkDownParentheses();

        ExpressionSyntax kindInvocation = (left == info.KindExpression)
            ? binaryExpression.Right.WalkDownParentheses()
            : left;

        if (kindInvocation is ConditionalAccessExpressionSyntax conditionalAccess)
        {
            var memberBinding = (MemberBindingExpressionSyntax)((InvocationExpressionSyntax)conditionalAccess.WhenNotNull).Expression;

            dotToken = memberBinding.OperatorToken;
            receiverSpan = TextSpan.FromBounds(conditionalAccess.SpanStart, dotToken.FullSpan.End);

            return conditionalAccess.Expression.AppendToTrailingTrivia(conditionalAccess.OperatorToken.GetAllTrivia());
        }

        var memberAccess = (MemberAccessExpressionSyntax)((InvocationExpressionSyntax)kindInvocation).Expression;

        dotToken = memberAccess.OperatorToken;
        receiverSpan = TextSpan.FromBounds(memberAccess.SpanStart, dotToken.FullSpan.End);

        return memberAccess.Expression;
    }

    // Returns comments that would be otherwise lost because they are not part of the receiver or the kind expression
    private static SyntaxTriviaList GetComments(ExpressionSyntax expression, TextSpan receiverSpan, TextSpan kindSpan)
    {
        SyntaxTriviaList comments = TriviaList();
        var previousKind = SyntaxKind.None;

        foreach (SyntaxTrivia trivia in expression.DescendantTrivia())
        {
            if (!expression.Span.Contains(trivia.Span)
                || receiverSpan.Contains(trivia.Span)
                || kindSpan.Contains(trivia.Span))
            {
                continue;
            }

            SyntaxKind kind = trivia.Kind();

            switch (kind)
            {
                case SyntaxKind.SingleLineCommentTrivia:
                {
                    if (!comments.LastOrDefault().IsKind(SyntaxKind.WhitespaceTrivia))
                        comments = comments.Add(Space);

                    comments = comments.Add(trivia);
                    break;
                }
                case SyntaxKind.MultiLineCommentTrivia:
                {
                    comments = comments.Add(trivia).Add(Space);
                    break;
                }
                case SyntaxKind.EndOfLineTrivia when previousKind == SyntaxKind.SingleLineCommentTrivia:
                case SyntaxKind.WhitespaceTrivia when comments.LastOrDefault().IsEndOfLineTrivia():
                {
                    comments = comments.Add(trivia);
                    break;
                }
            }

            previousKind = kind;
        }

        return comments;
    }
}
