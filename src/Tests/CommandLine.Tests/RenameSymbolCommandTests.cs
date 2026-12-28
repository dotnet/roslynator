// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CommandLine.Rename;
using Roslynator.Rename;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class RenameSymbolCommandTests
{
    private static readonly string _rootPath = Path.Combine(Path.GetTempPath(), "RenameSymbolCommandTests");

    [Theory]
    [InlineData(null, null, "A/C1.cs A/Two.cs")]
    [InlineData("Two.cs", null, "A/Two.cs")]
    [InlineData(null, "Two.cs", "A/C1.cs")]
    [InlineData("A/Two.cs", null, "")]
    public static async Task Project_FileFilter(string include, string exclude, string expected)
    {
        using var workspace = new AdhocWorkspace();
        ProjectId projectId = AddProject(workspace, "A");

        await RenameAsync(workspace.CurrentSolution.GetProject(projectId), Path.Combine(_rootPath, "A"), include, exclude);

        Assert.Equal(expected, await GetRenamedFilesAsync(workspace));
    }

    [Theory]
    [InlineData(null, null, "A/C1.cs A/Two.cs B/C1.cs B/Two.cs")]
    [InlineData("A/Two.cs", null, "A/Two.cs")]
    [InlineData("Two.cs", null, "")]
    [InlineData(null, "A/Two.cs", "A/C1.cs B/C1.cs B/Two.cs")]
    [InlineData(null, "A/**", "B/C1.cs B/Two.cs")]
    [InlineData(null, "**/Two.cs", "A/C1.cs B/C1.cs")]
    public static async Task Solution_FileFilter(string include, string exclude, string expected)
    {
        using var workspace = new AdhocWorkspace();
        AddProject(workspace, "A");
        AddProject(workspace, "B");

        await RenameAsync(workspace.CurrentSolution, _rootPath, include, exclude);

        Assert.Equal(expected, await GetRenamedFilesAsync(workspace));
    }

    private static ProjectId AddProject(AdhocWorkspace workspace, string name)
    {
        string directoryPath = Path.Combine(_rootPath, name);

        ProjectId projectId = ProjectId.CreateNewId();

        IEnumerable<DocumentInfo> documents = new[] { "C1", "Two" }.Select(typeName =>
        {
            SourceText source = SourceText.From($"class {typeName} {{ void Foo() {{ }} }}");

            return DocumentInfo.Create(
                DocumentId.CreateNewId(projectId),
                $"{typeName}.cs",
                loader: TextLoader.From(TextAndVersion.Create(source, VersionStamp.Create())),
                filePath: Path.Combine(directoryPath, $"{typeName}.cs"));
        });

        return workspace.AddProject(ProjectInfo.Create(
            projectId,
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: Path.Combine(directoryPath, $"{name}.csproj"),
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            documents: documents,
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)])).Id;
    }

    private static async Task RenameAsync(ProjectOrSolution projectOrSolution, string rootDirectoryPath, string include, string exclude)
    {
        FileSystemFilter filter = FileSystemFilter.CreateOrDefault(
            (include is not null) ? [include] : [],
            (exclude is not null) ? [exclude] : []);

        if (filter is not null)
            filter.RootDirectoryPath = rootDirectoryPath;

        var command = new RenameSymbolCommand(
            new RenameSymbolCommandLineOptions(),
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: filter,
            scopeFilter: RenameScopeFilter.Member,
            errorResolution: CliCompilationErrorResolution.None,
            ignoredCompilerDiagnostics: null,
            codeContext: -1,
            predicate: symbol => symbol.Name == "Foo",
            getNewName: _ => "Bar");

        await command.ExecuteAsync(projectOrSolution);
    }

    private static async Task<string> GetRenamedFilesAsync(Workspace workspace)
    {
        var paths = new List<string>();

        foreach (Document document in workspace.CurrentSolution.Projects.SelectMany(f => f.Documents))
        {
            SourceText text = await document.GetTextAsync();

            if (text.ToString().Contains("Bar"))
                paths.Add($"{document.Project.Name}/{document.Name}");
        }

        return string.Join(" ", paths.Order());
    }
}
