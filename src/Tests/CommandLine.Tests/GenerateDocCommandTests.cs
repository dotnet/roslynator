// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Documentation;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class GenerateDocCommandTests : IDisposable
{
    private readonly string _rootPath;
    private readonly string _projectPath;

    public GenerateDocCommandTests()
    {
        _rootPath = Path.Combine(Path.GetTempPath(), "RoslynatorTests_" + Guid.NewGuid().ToString("N"));
        _projectPath = Path.Combine(_rootPath, "src", "A", "A.csproj");

        Directory.CreateDirectory(Path.GetDirectoryName(_projectPath));
        File.WriteAllText(_projectPath, "");
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
            Directory.Delete(_rootPath, recursive: true);
    }

    [Theory]
    [InlineData(nameof(DocumentationHost.GitHub), "README.md")]
    [InlineData(nameof(DocumentationHost.Docusaurus), "index.md")]
    [InlineData(nameof(DocumentationHost.Sphinx), "index.md")]
    public async Task RootFile_OutputDirectoryExists(string host, string rootFileName)
    {
        string output = CreateDirectory("doc");
        string oldFilePath = Path.Combine(output, "old.md");
        File.WriteAllText(oldFilePath, "");

        CommandStatus status = await GenerateDocAsync(output, Enum.Parse<DocumentationHost>(host));

        Assert.Equal(CommandStatus.Success, status);
        Assert.False(File.Exists(oldFilePath));
        Assert.True(File.Exists(Path.Combine(output, rootFileName)));
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", rootFileName)));
    }

    [Theory]
    [InlineData("doc/root/index.md")]
    [InlineData("root.md")]
    public async Task RootFilePath_OutputDirectoryExists(string rootFilePath)
    {
        string output = CreateDirectory("doc");
        rootFilePath = Path.Combine(_rootPath, rootFilePath);

        CommandStatus status = await GenerateDocAsync(output, rootFilePath: rootFilePath);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(rootFilePath));
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", "README.md")));
    }

    [Theory]
    [InlineData("src/A")]
    [InlineData("src/A/")]
    [InlineData("src")]
    [InlineData("doc/../src")]
    public async Task OutputDirectoryContainsProject_Fail(string output)
    {
        CommandStatus status = await GenerateDocAsync(Path.Combine(_rootPath, output));

        Assert.Equal(CommandStatus.Fail, status);
        Assert.True(File.Exists(_projectPath));
        Assert.Single(Directory.GetFileSystemEntries(Path.GetDirectoryName(_projectPath)));
    }

    [Fact]
    public async Task OutputDirectoryContainsProject_NoDelete_Success()
    {
        string output = Path.GetDirectoryName(_projectPath);

        CommandStatus status = await GenerateDocAsync(output, noDelete: true);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(_projectPath));
        Assert.True(File.Exists(Path.Combine(output, "README.md")));
    }

    [Theory]
    [InlineData("a", "a", true)]
    [InlineData("a", "a/", true)]
    [InlineData("a/", "a", true)]
    [InlineData("a", ".", true)]
    [InlineData("a/b/c.csproj", "a", true)]
    [InlineData("a", "a/b/..", true)]
    [InlineData("a", "/", true)]
    [InlineData("a", "a/b", false)]
    [InlineData("ab", "a", false)]
    [InlineData("a", "ab", false)]
    public void IsSameOrContainedIn(string path, string directoryPath, bool expected)
    {
        Assert.Equal(expected, GenerateDocCommand.IsSameOrContainedIn(path, directoryPath));
    }

    [Fact]
    public void IsSameOrContainedIn_DifferentCase()
    {
        Assert.Equal(!OperatingSystem.IsLinux(), GenerateDocCommand.IsSameOrContainedIn("A/b.csproj", "a"));
    }

    [Theory]
    [InlineData(null, "**/Two.cs")]
    [InlineData("**/C1.cs", null)]
    public async Task FileSystemFilter_ExcludesType(string include, string exclude)
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault(
            (include is not null) ? [include] : [],
            (exclude is not null) ? [exclude] : []);

        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(output, fileSystemFilter: filter);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", "README.md")));
        Assert.False(Directory.Exists(Path.Combine(output, "N", "Two")));
        Assert.DoesNotContain("Two", File.ReadAllText(Path.Combine(output, "README.md")));
        Assert.DoesNotContain("Two", File.ReadAllText(Path.Combine(output, "N", "README.md")));
    }

    [Theory]
    [InlineData("P.cs", "M1", "M2")]
    [InlineData("P.g2.cs", "M2", "M1")]
    public async Task FileSystemFilter_PartialType(string include, string includedMember, string excludedMember)
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([$"**/{include}"], []);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("P.cs", "namespace N; public partial class P { public void M1() { } }"),
                ("P.g2.cs", "namespace N; public partial class P { public void M2() { } }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string typePath = Path.Combine(output, "N", "P");
        string content = File.ReadAllText(Path.Combine(typePath, "README.md"));

        Assert.Contains(includedMember, content);
        Assert.DoesNotContain(excludedMember, content);
        Assert.True(File.Exists(Path.Combine(typePath, "-ctor", "README.md")));
        Assert.True(File.Exists(Path.Combine(typePath, includedMember, "README.md")));
        Assert.False(Directory.Exists(Path.Combine(typePath, excludedMember)));
    }

    [Fact]
    public async Task FileSystemFilter_PartialType_AllFilesExcluded()
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([], ["**/P*.cs"]);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("C.cs", "namespace N; public class C { }"),
                ("P.cs", "namespace N; public partial class P { }"),
                ("P.g2.cs", "namespace N; public partial class P { }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(Directory.Exists(Path.Combine(output, "N", "C")));
        Assert.False(Directory.Exists(Path.Combine(output, "N", "P")));
    }

    private string CreateDirectory(string name)
    {
        return Directory.CreateDirectory(Path.Combine(_rootPath, name)).FullName;
    }

    private async Task<CommandStatus> GenerateDocAsync(
        string output,
        DocumentationHost host = DocumentationHost.GitHub,
        string rootFilePath = null,
        bool noDelete = false,
        FileSystemFilter fileSystemFilter = null,
        (string name, string source)[] files = null)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: _projectPath,
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        files ??= new (string name, string source)[]
        {
            ("C1.cs", "namespace N; public class C1 { public void M() { } }"),
            ("Two.cs", "namespace N; public class Two { public void M() { } }"),
        };

        foreach ((string name, string source) in files)
        {
            project = workspace.AddDocument(DocumentInfo.Create(
                DocumentId.CreateNewId(project.Id),
                name,
                loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
                filePath: Path.Combine(Path.GetDirectoryName(_projectPath), name))).Project;
        }

        var options = new GenerateDocCommandLineOptions()
        {
            Heading = "API",
            Output = output,
            RootFilePath = rootFilePath,
            NoDelete = noDelete,
            MaxDerivedTypes = 5,
        };

        var command = new GenerateDocCommand(
            options,
            depth: DocumentationDepth.Member,
            ignoredRootParts: RootDocumentationParts.None,
            ignoredNamespaceParts: NamespaceDocumentationParts.None,
            ignoredTypeParts: TypeDocumentationParts.None,
            ignoredMemberParts: MemberDocumentationParts.None,
            ignoredCommonParts: CommonDocumentationParts.None,
            ignoredTitleParts: SymbolTitleParts.None,
            omitMemberParts: OmitMemberParts.None,
            includeContainingNamespaceFilter: IncludeContainingNamespaceFilter.None,
            visibility: Visibility.Public,
            documentationHost: host,
            filesLayout: FilesLayout.Hierarchical,
            groupByCommonNamespace: false,
            inheritanceStyle: InheritanceStyle.Horizontal,
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: fileSystemFilter);

        CommandResult result = await command.ExecuteAsync(project);

        return result.Status;
    }
}
