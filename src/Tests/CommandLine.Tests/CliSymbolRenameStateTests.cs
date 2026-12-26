// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CommandLine.Rename;
using Roslynator.Rename;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class CliSymbolRenameStateTests
{
    private const string Source = @"
class T1 { }
class T2 { }
class T3 { }

class C
{
    void M1() { }
    void M2() { }
    void M3() { }

    int M()
    {
        int v1 = 1;
        int v2 = 2;
        int v3 = 3;
        return v1 + v2 + v3;
    }
}
";

    // The order in which types and members are processed is not defined so only counts are verified.
    [Theory]
    [InlineData("T", "Yes,Yes,Yes", 3)]
    [InlineData("T", "YesToAll", 3)]
    [InlineData("T", "No,Yes,No", 1)]
    [InlineData("T", "None,None,None", 0)]
    [InlineData("T", "NoToAll", 0)]
    [InlineData("T", "Yes,NoToAll", 1)]
    [InlineData("M", "Yes,Yes,Yes", 3)]
    [InlineData("M", "YesToAll", 3)]
    [InlineData("M", "No,Yes,No", 1)]
    [InlineData("M", "None,None,None", 0)]
    [InlineData("M", "NoToAll", 0)]
    [InlineData("M", "Yes,NoToAll", 1)]
    [InlineData("v", "Yes,Yes,Yes", 3)]
    [InlineData("v", "YesToAll", 3)]
    [InlineData("v", "No,Yes,No", 1)]
    [InlineData("v", "None,None,None", 0)]
    [InlineData("v", "NoToAll", 0)]
    [InlineData("v", "Yes,NoToAll", 1)]
    public static async Task Ask(string prefix, string answers, int expectedRenameCount)
    {
        var dialog = new TestDialog(answers);

        (string text, int symbolCount) = await RenameAsync(prefix, f => f.Name + "_new", dialog, ask: true);

        Assert.Equal(expectedRenameCount, CountDeclarations(text, prefix + @"\d_new"));
        Assert.Equal(3 - expectedRenameCount, CountDeclarations(text, prefix + @"\d"));
        Assert.Empty(dialog.Answers);

        // each symbol is processed exactly once
        Assert.Equal(3, symbolCount);
    }

    // The first rename does not cause an error, the other two do.
    [Theory]
    [InlineData("T", "Yes,Yes", 3)]
    [InlineData("T", "YesToAll", 3)]
    [InlineData("T", "No,No", 1)]
    [InlineData("T", "NoToAll", 1)]
    [InlineData("v", "Yes,Yes", 3)]
    [InlineData("v", "YesToAll", 3)]
    [InlineData("v", "No,No", 1)]
    [InlineData("v", "No,Yes", 2)]
    [InlineData("v", "NoToAll", 1)]
    public static async Task OnErrorAsk(string prefix, string answers, int expectedRenameCount)
    {
        var dialog = new TestDialog(answers);

        (string text, _) = await RenameAsync(prefix, _ => "same", dialog, errorResolution: CliCompilationErrorResolution.Ask);

        Assert.Equal(expectedRenameCount, CountDeclarations(text, "same"));
        Assert.Empty(dialog.Answers);
    }

    [Theory]
    [InlineData("Yes,Yes,Yes")]
    [InlineData("Yes,YesToAll,Yes")]
    public static async Task AskAndOnErrorAsk_PromptsOncePerSymbol(string answers)
    {
        var dialog = new TestDialog(answers);

        (string text, _) = await RenameAsync("v", _ => "same", dialog, ask: true, errorResolution: CliCompilationErrorResolution.Ask);

        Assert.Equal(3, CountDeclarations(text, "same"));
        Assert.Empty(dialog.Answers);
    }

    [Fact]
    public static async Task OnErrorSkip()
    {
        (string text, _) = await RenameAsync("v", _ => "same", new TestDialog(""), errorResolution: CliCompilationErrorResolution.Skip);

        Assert.Equal(1, CountDeclarations(text, "same"));
    }

    [Fact]
    public static async Task OnErrorAbort()
    {
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => RenameAsync("v", _ => "same", new TestDialog(""), errorResolution: CliCompilationErrorResolution.Abort));
    }

    [Theory]
    [InlineData("Skip")]
    [InlineData("Abort")]
    [InlineData("Ask")]
    public static async Task OnError_ExistingErrorIsIgnored(string errorResolution)
    {
        const string source = @"
class T1 { }
class T2 { Missing x; }
class T3 { }
";
        (string text, _) = await RenameAsync(
            "T",
            f => f.Name + "_new",
            new TestDialog(""),
            errorResolution: Enum.Parse<CliCompilationErrorResolution>(errorResolution),
            source: source);

        Assert.Equal(3, CountDeclarations(text, @"T\d_new"));
    }

    [Theory]
    [InlineData("Yes,No", 1)]
    [InlineData("No,Yes", 1)]
    [InlineData("Yes,Yes", 2)]
    [InlineData("No,No", 0)]
    [InlineData("No,YesToAll", 1)]
    public static async Task Ask_OverloadsAreConfirmedSeparately(string answers, int expectedRenameCount)
    {
        const string source = @"
class C
{
    void M1(int x) { M1(x); }
    void M1(string x) { M1(x); }
}
";
        var dialog = new TestDialog(answers);

        (string text, _) = await RenameAsync("M", f => f.Name + "_new", dialog, ask: true, source: source);

        Assert.Equal(expectedRenameCount, CountDeclarations(text, "M1_new"));
        Assert.Equal(2 - expectedRenameCount, CountDeclarations(text, "M1"));
        Assert.Empty(dialog.Answers);
    }

    // Asking for a new name would fail because the test does not run in an interactive console.
    [Fact]
    public static async Task Interactive_NoToAll_DoesNotAskForNewName()
    {
        (string text, int symbolCount) = await RenameAsync(
            "v",
            f => f.Name + "_new",
            new TestDialog(""),
            ask: true,
            interactive: true,
            noToAll: true);

        Assert.Equal(Source, text);
        Assert.Equal(3, symbolCount);
    }

    private static int CountDeclarations(string text, string namePattern)
    {
        return Regex.Count(text, $@"\b(class|void|int) {namePattern}\b");
    }

    private static async Task<(string text, int symbolCount)> RenameAsync(
        string prefix,
        Func<ISymbol, string> getNewName,
        IUserDialog dialog,
        bool ask = false,
        CliCompilationErrorResolution errorResolution = CliCompilationErrorResolution.None,
        string source = Source,
        bool interactive = false,
        bool noToAll = false)
    {
        using var workspace = new AdhocWorkspace();
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "Test",
            "Test",
            LanguageNames.CSharp,
            filePath: "Test.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }));
        Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));

        int symbolCount = 0;

        var state = new CliSymbolRenameState(
            document.Project.Solution,
            predicate: symbol => Regex.IsMatch(symbol.Name, $@"^{prefix}\d"),
            getNewName: symbol =>
            {
                symbolCount++;
                return getNewName(symbol);
            },
            ask: ask,
            interactive: interactive,
            codeContext: -1,
            errorResolution: errorResolution,
            options: new SymbolRenamerOptions()
            {
                SkipTypes = prefix != "T",
                SkipMembers = prefix != "M",
                SkipLocals = prefix != "v",
            })
        {
            UserDialog = dialog
        };

        if (noToAll)
            state.DryRun = true;

        await state.RenameSymbolsAsync(document.Project);

        SourceText text = await workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

        return (text.ToString(), symbolCount);
    }

    private class TestDialog : IUserDialog
    {
        public TestDialog(string answers)
        {
            Answers = new Queue<DialogResult>(answers
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(f => Enum.Parse<DialogResult>(f)));
        }

        public Queue<DialogResult> Answers { get; }

        // throws if there are more prompts than expected
        public DialogResult ShowDialog(string text) => Answers.Dequeue();
    }
}
