// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using Xunit;

namespace Roslynator.CommandLine.Tests;

[Collection(nameof(FixCommandTests))]
public static class FixCommandTests
{
    private const string UnusedVariable = "int unused;";

    private const string SourceToFormat = "interface   I { }";

    private static readonly string _rootPath = Path.Combine(Path.GetTempPath(), "FixCommandTests");

    private static readonly string _source = $"class C {{ void M() {{ {UnusedVariable} }} }}";

    private static readonly string _sourceWithErrors = $"class C {{ void M() {{ {UnusedVariable} {string.Concat(Enumerable.Range(1, 12).Select(f => $"Missing{f}(); "))}}} }}";

    [Fact]
    public static async Task Project_NoCompilerErrors_Success()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _source);

        CommandStatus status = await FixAsync(document.Project);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(await IsFixedAsync(document));
    }

    [Fact]
    public static async Task Project_CompilerErrors_NotSuccess()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _sourceWithErrors);

        CommandStatus status = await FixAsync(document.Project);

        Assert.Equal(CommandStatus.NotSuccess, status);
        Assert.False(await IsFixedAsync(document));
    }

    [Fact]
    public static async Task Project_IgnoreCompilerErrors_Success()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _sourceWithErrors);

        CommandStatus status = await FixAsync(document.Project, ignoreCompilerErrors: true);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(await IsFixedAsync(document));
    }

    [Fact]
    public static async Task Project_IgnoredCompilerDiagnostics_Success()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _sourceWithErrors);

        CommandStatus status = await FixAsync(document.Project, ignoredCompilerDiagnostics: ["CS0103"]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(await IsFixedAsync(document));
    }

    [Fact]
    public static async Task Solution_CompilerErrorsInFirstProject_NotSuccess()
    {
        using var workspace = new AdhocWorkspace();
        Document first = AddProject(workspace, "A", _sourceWithErrors);
        Document second = AddProject(workspace, "B", _source, first.Project.Id);

        CommandStatus status = await FixAsync(workspace.CurrentSolution);

        Assert.Equal(CommandStatus.NotSuccess, status);
        Assert.False(await IsFixedAsync(first));
        Assert.False(await IsFixedAsync(second));
    }

    [Fact]
    public static async Task Solution_CompilerErrorsInLastProject_NotSuccess()
    {
        using var workspace = new AdhocWorkspace();
        Document first = AddProject(workspace, "A", _source);
        Document second = AddProject(workspace, "B", _sourceWithErrors, first.Project.Id);

        CommandStatus status = await FixAsync(workspace.CurrentSolution);

        Assert.Equal(CommandStatus.NotSuccess, status);
        Assert.True(await IsFixedAsync(first));
        Assert.False(await IsFixedAsync(second));
    }

    [Theory]
    [InlineData("C1.cs", null)]
    [InlineData(null, "Two.cs")]
    public static async Task Project_FormatAndFileBanner_FileFilter(string include, string exclude)
    {
        using var workspace = new AdhocWorkspace();
        ProjectId projectId = AddProject(workspace, "A", _source).Project.Id;
        Document included = AddDocumentToFormat(workspace, projectId, "A", "C1");
        Document excluded = AddDocumentToFormat(workspace, projectId, "A", "Two");

        await FixAsync(
            workspace.CurrentSolution.GetProject(projectId),
            fileSystemFilter: CreateFileSystemFilter(Path.Combine(_rootPath, "A"), include, exclude),
            format: true,
            fileBanner: "Banner");

        await VerifyFormattedWithBannerAsync(included);
        await VerifyUnchangedAsync(excluded);
    }

    [Theory]
    [InlineData("A/C1.cs", null)]
    [InlineData(null, "B/**")]
    public static async Task Solution_FormatAndFileBanner_FileFilter(string include, string exclude)
    {
        using var workspace = new AdhocWorkspace();
        ProjectId first = AddProject(workspace, "A", _source).Project.Id;
        ProjectId second = AddProject(workspace, "B", _source).Project.Id;
        Document included = AddDocumentToFormat(workspace, first, "A", "C1");
        Document excluded = AddDocumentToFormat(workspace, second, "B", "C1");

        await FixAsync(
            workspace.CurrentSolution,
            fileSystemFilter: CreateFileSystemFilter(_rootPath, include, exclude),
            format: true,
            fileBanner: "Banner");

        await VerifyFormattedWithBannerAsync(included);
        await VerifyUnchangedAsync(excluded);
    }

    private static FileSystemFilter CreateFileSystemFilter(string rootDirectoryPath, string include, string exclude)
    {
        FileSystemFilter filter = FileSystemFilter.CreateOrDefault(
            (include is not null) ? [include] : [],
            (exclude is not null) ? [exclude] : []);

        filter.RootDirectoryPath = rootDirectoryPath;

        return filter;
    }

    private static Document AddDocumentToFormat(AdhocWorkspace workspace, ProjectId projectId, string directoryName, string name)
    {
        return workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(projectId),
            $"{name}.cs",
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(SourceToFormat), VersionStamp.Create())),
            filePath: Path.Combine(_rootPath, directoryName, $"{name}.cs")));
    }

    private static async Task VerifyFormattedWithBannerAsync(Document document)
    {
        string text = await GetCurrentTextAsync(document);

        Assert.StartsWith("//Banner", text);
        Assert.EndsWith("interface I { }", text);
    }

    private static async Task VerifyUnchangedAsync(Document document)
    {
        Assert.Equal(SourceToFormat, await GetCurrentTextAsync(document));
    }

    private static Document AddProject(AdhocWorkspace workspace, string name, string source, params ProjectId[] projectReferences)
    {
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: $"{name}.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            projectReferences: projectReferences.Select(f => new ProjectReference(f)),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        return workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
    }

    private static async Task<bool> IsFixedAsync(Document document)
    {
        return !(await GetCurrentTextAsync(document)).Contains(UnusedVariable);
    }

    private static async Task<string> GetCurrentTextAsync(Document document)
    {
        SourceText text = await document.Project.Solution.Workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

        return text.ToString();
    }

    private static async Task<CommandStatus> FixAsync(
        ProjectOrSolution projectOrSolution,
        bool ignoreCompilerErrors = false,
        IEnumerable<string> ignoredCompilerDiagnostics = null,
        FileSystemFilter fileSystemFilter = null,
        bool format = false,
        string fileBanner = null)
    {
        var options = new FixCommandLineOptions()
        {
            AnalyzerAssemblies = new string[] { typeof(FixCommandTests).Assembly.Location },
            BatchSize = -1,
            FileBanner = fileBanner,
            Format = format,
            IgnoreCompilerErrors = ignoreCompilerErrors,
            IgnoredCompilerDiagnostics = ignoredCompilerDiagnostics,
            MaxIterations = -1,
        };

        var command = new FixCommand(
            options,
            severityLevel: CodeFixerOptions.Default.SeverityLevel,
            diagnosticFixMap: [],
            diagnosticFixerMap: [],
            fixAllScope: FixAllScope.Project,
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: fileSystemFilter);

        TextReader originalIn = Console.In;

        try
        {
            // Debug build of CodeFixer asks whether to stop.
            Console.SetIn(new StringReader("Y"));

            return (await command.ExecuteAsync(projectOrSolution)).Status;
        }
        finally
        {
            Console.SetIn(originalIn);
        }
    }

    [ExportCodeFixProvider(LanguageNames.CSharp)]
    private sealed class RemoveUnusedVariableCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds => ["CS0168"];

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);

            LocalDeclarationStatementSyntax statement = root
                .FindNode(context.Span)
                .FirstAncestorOrSelf<LocalDeclarationStatementSyntax>();

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Remove unused variable",
                    _ => Task.FromResult(context.Document.WithSyntaxRoot(root.RemoveNode(statement, SyntaxRemoveOptions.KeepNoTrivia))),
                    equivalenceKey: nameof(RemoveUnusedVariableCodeFixProvider)),
                context.Diagnostics);
        }
    }
}
