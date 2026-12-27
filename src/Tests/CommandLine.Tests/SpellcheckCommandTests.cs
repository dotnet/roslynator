// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Spelling;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class SpellcheckCommandTests
{
    // The word list is empty so every word in a literal is reported.
    // Sources are not written as raw strings because the released CLI, which checks spelling of this repository, cannot process them.
    [Theory]
    [InlineData("\"first second\"")]
    [InlineData("@\"first second\"")]
    [InlineData("$\"first {1} second\"")]
    [InlineData("\"\"\"first \"quoted\" second\"\"\"")]
    [InlineData("\"\"\"\"first \"\"\" second\"\"\"\"")]
    [InlineData("\"\"\"\n        first\n          \"quoted\"\n\n        second\n        \"\"\"")]
    [InlineData("\"\"\"\r\n        first\r\n        second\r\n        \"\"\"")]
    [InlineData("$\"\"\"first {1} second\"\"\"")]
    [InlineData("$$\"\"\"\n        first {{1}} {second}\n        second\n        \"\"\"")]
    public static async Task Literal_FixesMisspelling(string literal)
    {
        string source = CreateSource(literal);

        (SpellcheckCommandResult result, string newSource) = await SpellcheckAsync(source);

        Assert.Equal(source.Replace("second", "replacement"), newSource);

        SpellingFixResult[] fixes = result.SpellingResults.Where(f => f.HasFix).ToArray();

        Assert.NotEmpty(fixes);
        Assert.All(fixes, f => Assert.Equal("second", f.Value));
        Assert.Contains(result.SpellingResults, f => !f.HasFix && f.Value == "first");
    }

    [Theory]
    [InlineData("\"\"\"first second\"\"\"")]
    [InlineData("\"\"\"\n        first\n        second\n        \"\"\"")]
    public static async Task RawStringLiteral_DryRun_ReportsMisspelling(string literal)
    {
        string source = CreateSource(literal);

        (SpellcheckCommandResult result, string newSource) = await SpellcheckAsync(source, dryRun: true);

        Assert.Equal(CommandStatus.NotSuccess, result.Status);
        Assert.Equal(source, newSource);
        Assert.Equal(["first", "second"], result.SpellingResults.Select(f => f.Value));
        Assert.Equal([source.IndexOf("first"), source.IndexOf("second")], result.SpellingResults.Select(f => f.Index));
    }

    // Escape sequences are separated from words because the released CLI reads them as a part of the word.
    [Theory]
    [InlineData("\\t")]
    [InlineData("\\n")]
    [InlineData("\\\"")]
    [InlineData("\\\\")]
    [InlineData("\\\\\\n")]
    [InlineData(" \\u00e1 ")]
    [InlineData(" \\x41 ")]
    [InlineData(" \\U0001F600 ")]
    public static async Task EscapeSequence_IsNotPartOfWord(string escape)
    {
        foreach (string prefix in new[] { "", "$" })
        {
            string source = CreateSource($"{prefix}\"first{escape}second{escape}\"");

            (SpellcheckCommandResult result, string newSource) = await SpellcheckAsync(source);

            Assert.Equal(source.Replace("second", "replacement"), newSource);
            Assert.Equal(["first", "second"], result.SpellingResults.Select(f => f.Value));
            Assert.Equal([source.IndexOf("first"), source.IndexOf("second")], result.SpellingResults.Select(f => f.Index));
        }
    }

    [Theory]
    [InlineData("\\u00e1")]
    [InlineData("\\x41")]
    [InlineData("\\U0001F600")]
    public static async Task CharacterCode_AdjacentWordIsSkipped(string escape)
    {
        foreach (string prefix in new[] { "", "$" })
        {
            string source = CreateSource($"{prefix}\"first {escape}second second{escape} second{escape}second\"");

            (SpellcheckCommandResult result, string newSource) = await SpellcheckAsync(source);

            Assert.Equal(source, newSource);
            Assert.Equal(["first"], result.SpellingResults.Select(f => f.Value));
        }
    }

    [Theory]
    [InlineData("@\"", "\"")]
    [InlineData("$@\"", "\"")]
    [InlineData("\"\"\"", "\"\"\"")]
    [InlineData("$\"\"\"", "\"\"\"")]
    public static async Task LiteralWithoutEscapeSequences_BackslashIsNotEscape(string start, string end)
    {
        string source = CreateSource($"{start}first \\second{end}");

        (SpellcheckCommandResult result, string newSource) = await SpellcheckAsync(source);

        Assert.Equal(source.Replace("second", "replacement"), newSource);
        Assert.Equal(["first", "second"], result.SpellingResults.Select(f => f.Value));
    }

    private static string CreateSource(string literal)
    {
        return $"class C\n{{\n    string M()\n    {{\n        return {literal};\n    }}\n}}\n";
    }

    private static async Task<(SpellcheckCommandResult result, string source)> SpellcheckAsync(string source, bool dryRun = false)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: "A.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));

        var command = new SpellcheckCommand(
            new SpellcheckCommandLineOptions() { DryRun = dryRun, MinWordLength = 3, MaxWordLength = int.MaxValue },
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: null,
            spellingData: new SpellingData(
                WordList.Default,
                WordList.Default,
                FixList.Empty.Add("second", new SpellingFix("replacement", SpellingFixKind.Predefined))),
            visibility: Visibility.Public,
            scopeFilter: SpellingScopeFilter.Literal);

        SpellcheckCommandResult result = await command.ExecuteAsync(document.Project);

        SourceText newText = await workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

        return (result, newText.ToString());
    }
}
