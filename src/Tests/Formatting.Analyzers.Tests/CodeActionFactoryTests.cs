// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Formatting.CodeFixes.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

public class CodeActionFactoryTests
{
    // https://github.com/dotnet/roslynator/issues/1877
    [Fact]
    public async Task RegisterCodeFixesAsync_IncompleteStatement_RegistersNoFixInsteadOfThrowing()
    {
        const string source = "class C { void M(object original) { var clone.ToString(); } }";

        using var workspace = new AdhocWorkspace();

        Project project = workspace
            .AddProject("Test", LanguageNames.CSharp)
            .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));

        Document document = project.AddDocument("Test.cs", source);

        SyntaxTree tree = await document.GetSyntaxTreeAsync();
        int position = source.IndexOf("clone", StringComparison.Ordinal) + "clone".Length;

        Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticRules.PutStatementOnItsOwnLine,
            Location.Create(tree, new TextSpan(position, 0)));

        var actions = new List<CodeAction>();

        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new StatementCodeFixProvider().RegisterCodeFixesAsync(context);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_IncompleteStatementAroundArrowToken_RegistersNoFix()
    {
        const string source = "class C { string M() . => ; }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.PlaceNewLineAfterOrBeforeArrowToken,
            source.IndexOf("=>", StringComparison.Ordinal));

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_IncompleteStatementAroundEqualsToken_RegistersNoFix()
    {
        const string source = "class C { int x . = 1 ; }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.PlaceNewLineAfterOrBeforeEqualsToken,
            source.IndexOf('='));

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_EqualsTokenNextToSkippedTokens_RegistersFixForValidSide()
    {
        const string source = "class C { int x = 1 ) ; }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.PlaceNewLineAfterOrBeforeEqualsToken,
            source.IndexOf('='));

        CodeAction action = Assert.Single(actions);
        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None);
        Solution changedSolution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        Document changedDocument = Assert.Single(changedSolution.Projects.Single().Documents);
        Assert.NotEqual(source, (await changedDocument.GetTextAsync()).ToString());
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_ArrowTokenNextToSkippedTokens_RegistersFixForValidSide()
    {
        const string source = "class C { string M() => 1 ) ; }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.PlaceNewLineAfterOrBeforeArrowToken,
            source.IndexOf("=>", StringComparison.Ordinal));

        CodeAction action = Assert.Single(actions);
        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None);
        Solution changedSolution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        Document changedDocument = Assert.Single(changedSolution.Projects.Single().Documents);
        Assert.NotEqual(source, (await changedDocument.GetTextAsync()).ToString());
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_TokenBetweenMultiLineComments_RegistersNoFix()
    {
        const string source = "class C { int x /*a*/ = /*b*/ 1; }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.PlaceNewLineAfterOrBeforeEqualsToken,
            source.IndexOf('='));

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixesAsync_IncompleteBlankLine_RegistersNoFix()
    {
        const string source = "class C { void M() {} . void N() {} }";

        List<CodeAction> actions = await RegisterCodeFixesAsync(
            source,
            DiagnosticRules.AddBlankLineBetweenClosingBraceAndNextStatement,
            source.IndexOf('}') + 1);

        Assert.Empty(actions);
    }

    private static async Task<List<CodeAction>> RegisterCodeFixesAsync(
        string source,
        DiagnosticDescriptor descriptor,
        int position)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace
            .AddProject("Test", LanguageNames.CSharp)
            .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));

        Document document = project.AddDocument("Test.cs", source);

        SyntaxTree tree = await document.GetSyntaxTreeAsync();

        Diagnostic diagnostic = Diagnostic.Create(
            descriptor,
            Location.Create(tree, new TextSpan(position, 0)));

        var actions = new List<CodeAction>();

        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new SyntaxTokenCodeFixProvider().RegisterCodeFixesAsync(context);

        return actions;
    }
}
