// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FormatCommandTests
{
    private const string Unformatted =
        """
        class C
        {
        void M( ) { }
        }
        """;

    private const string Formatted =
        """
        class C
        {
            void M() { }
        }
        """;

    [Fact]
    public static async Task Solution_ChangesAreApplied()
    {
        using var workspace = new AdhocWorkspace();
        Document first = AddProject(workspace, "A", "A.cs", Unformatted);
        Document second = AddProject(workspace, "B", "B.cs", Unformatted);

        await VerifyFormatAsync(workspace, expectedCount: 2);

        Assert.Equal(Formatted.ReplaceLineEndings(), await GetTextAsync(first));
        Assert.Equal(Formatted.ReplaceLineEndings(), await GetTextAsync(second));

        await VerifyFormatAsync(workspace, expectedCount: 0);
    }

    [Fact]
    public static async Task Solution_FileInMultipleProjects_CountedOnce()
    {
        const string source =
            """
            class C
            {
            #if X
            void X( ) { }
            #else
            void Y( ) { }
            #endif
            void M( ) { }
            }
            """;
        const string expected =
            """
            class C
            {
            #if X
                void X() { }
            #else
                void Y() { }
            #endif
                void M() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A(x)", "A.cs", source, "X");
        AddProject(workspace, "A(y)", "A.cs", source);

        await VerifyFormatAsync(workspace, expectedCount: 1);

        Assert.Equal(expected.ReplaceLineEndings(), await GetTextAsync(document));
    }

    private static Document AddProject(AdhocWorkspace workspace, string name, string fileName, string source, params string[] preprocessorSymbols)
    {
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: $"{name}.csproj",
            parseOptions: new CSharpParseOptions(preprocessorSymbols: preprocessorSymbols)));

        return workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(project.Id),
            fileName,
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source.ReplaceLineEndings()), VersionStamp.Create())),
            filePath: Path.Combine(Path.GetTempPath(), fileName)));
    }

    private static async Task<string> GetTextAsync(Document document)
    {
        return (await document.Project.Solution.Workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync()).ToString().ReplaceLineEndings();
    }

    private static async Task VerifyFormatAsync(AdhocWorkspace workspace, int expectedCount)
    {
        var command = new FormatCommand(
            new FormatCommandLineOptions(),
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: null);

        FormatCommandResult result = await command.ExecuteAsync(workspace.CurrentSolution);

        Assert.Equal(expectedCount, result.Count);
        Assert.Equal((expectedCount > 0) ? CommandStatus.NotSuccess : CommandStatus.Success, result.Status);
    }
}
