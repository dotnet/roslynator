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
using Roslynator.CodeFixes;

namespace Roslynator.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ParenthesizedExpressionCodeFixProvider))]
[Shared]
public sealed class ParenthesizedExpressionCodeFixProvider : BaseCodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get { return ImmutableArray.Create(DiagnosticIdentifiers.RemoveRedundantParentheses); }
    }

#if ROSLYN_4_0
    public override FixAllProvider GetFixAllProvider()
    {
        // batch fixer merges text changes which does not work for nested parentheses
        return FixAllProvider.Create(
            async (context, document, diagnostics) => await FixAllAsync(document, diagnostics, context.CancellationToken).ConfigureAwait(false),
            WellKnownFixAllProviders.BatchFixer.GetSupportedFixAllScopes().ToImmutableArray());

        static async Task<Document> FixAllAsync(
            Document document,
            ImmutableArray<Diagnostic> diagnostics,
            CancellationToken cancellationToken)
        {
            SyntaxNode root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

            // remove inner parentheses first so that position of outer parentheses is not changed
            foreach (TextSpan span in diagnostics
                .Select(d => d.Location.SourceSpan)
                .OrderByDescending(span => span.Start))
            {
                if (!TryFindFirstAncestorOrSelf(root, span, out ParenthesizedExpressionSyntax parenthesizedExpression))
                    continue;

                // ((a + b)) >>> (a + b)
                // Outer parentheses may not be redundant after inner parentheses are removed.
                if (parenthesizedExpression.Expression.IsKind(SyntaxKind.ParenthesizedExpression)
                    && !parenthesizedExpression.IsParentKind(SyntaxKind.ParenthesizedExpression))
                {
                    continue;
                }

                SyntaxNode newRoot = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

                if (TryFindFirstAncestorOrSelf(newRoot, span, out parenthesizedExpression))
                    document = await DocumentRefactorings.RemoveParenthesesAsync(document, parenthesizedExpression, cancellationToken).ConfigureAwait(false);
            }

            return document;
        }
    }
#endif

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode root = await context.GetSyntaxRootAsync().ConfigureAwait(false);

        if (!TryFindFirstAncestorOrSelf(root, context.Span, out ParenthesizedExpressionSyntax parenthesizedExpression))
            return;

        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction = CodeActionFactory.RemoveParentheses(context.Document, parenthesizedExpression, equivalenceKey: GetEquivalenceKey(diagnostic));

        context.RegisterCodeFix(codeAction, diagnostic);
    }
}
