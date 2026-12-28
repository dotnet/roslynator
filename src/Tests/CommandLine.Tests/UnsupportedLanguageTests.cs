// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using Roslynator.CommandLine.Rename;
using Roslynator.Diagnostics;
using Roslynator.Documentation;
using Roslynator.FindSymbols;
using Roslynator.Rename;
using Roslynator.Spelling;
using Xunit;

namespace Roslynator.CommandLine.Tests;

/// <summary>
/// F# project is loaded into the workspace but it does not support compilation.
/// </summary>
public sealed class UnsupportedLanguageTests : IDisposable
{
    private const string Source =
        """
        namespace N;

        public class C
        {
        public void Foo( ) { int unused; }
        }
        """;

    private static readonly ProjectFilter _projectFilter = new(null, null, null, null, null);

    private readonly string _directoryPath = Directory.CreateTempSubdirectory("roslynator").FullName;

    private readonly AdhocWorkspace _workspace = new();

    private readonly Project _fsharpProject;

    private readonly Document _document;

    public UnsupportedLanguageTests()
    {
        ProjectId fsharpProjectId = AddProject("A", LanguageNames.FSharp, "A.fs", "module A").Project.Id;

        _document = AddProject("B", LanguageNames.CSharp, "B.cs", Source, fsharpProjectId);
        _fsharpProject = _workspace.CurrentSolution.GetProject(fsharpProjectId);

        Assert.False(_fsharpProject.SupportsCompilation);
    }

    public void Dispose()
    {
        _workspace.Dispose();
        Directory.Delete(_directoryPath, recursive: true);
    }

    [Fact]
    public async Task Analyze_Project()
    {
        AnalyzeCommandResult result = await CreateAnalyzeCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Empty(Assert.Single(result.AnalysisResults).CompilerDiagnostics);
    }

    [Fact]
    public async Task Analyze_Solution()
    {
        AnalyzeCommandResult result = await CreateAnalyzeCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(CommandStatus.NotSuccess, result.Status);

        DiagnosticInfo diagnostic = Assert.Single(result.AnalysisResults.SelectMany(f => f.CompilerDiagnostics));

        Assert.Equal("CS0168", diagnostic.Descriptor.Id);
    }

    [Fact]
    public async Task Fix_Project()
    {
        FixCommandResult result = await CreateFixCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Equal(ProjectFixKind.Skipped, Assert.Single(result.FixResults).Kind);
    }

    [Fact]
    public async Task Fix_Solution()
    {
        await CreateFixCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Contains("    public void Foo() {", await GetCurrentTextAsync());
    }

    [Fact]
    public async Task Format_Project()
    {
        FormatCommandResult result = await CreateFormatCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Equal(0, result.Count);
    }

    [Fact]
    public async Task Format_Solution()
    {
        FormatCommandResult result = await CreateFormatCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(1, result.Count);
        Assert.Contains("    public void Foo() {", await GetCurrentTextAsync());
    }

    [Fact]
    public async Task Spellcheck_Project()
    {
        SpellcheckCommandResult result = await CreateSpellcheckCommand().ExecuteAsync(_fsharpProject);

        Assert.Empty(result.SpellingResults);
    }

    [Fact]
    public async Task Spellcheck_Solution()
    {
        SpellcheckCommandResult result = await CreateSpellcheckCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Contains(result.SpellingResults, f => f.Value == "Foo");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ListSymbols_Project(bool documentation)
    {
        string content = await ListSymbolsAsync(_fsharpProject, documentation);

        Assert.DoesNotContain("class", content);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ListSymbols_Solution(bool documentation)
    {
        string content = await ListSymbolsAsync(_workspace.CurrentSolution, documentation);

        Assert.Contains("public class C", content);
    }

    [Fact]
    public async Task FindSymbol_Project()
    {
        CommandResult result = await CreateFindSymbolCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
    }

    [Fact]
    public async Task FindSymbol_Solution()
    {
        CommandResult result = await CreateFindSymbolCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.DoesNotContain("Foo", await GetCurrentTextAsync());
    }

    [Fact]
    public async Task RenameSymbol_Project()
    {
        RenameSymbolCommandResult result = await CreateRenameSymbolCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
    }

    [Fact]
    public async Task RenameSymbol_Solution()
    {
        RenameSymbolCommandResult result = await CreateRenameSymbolCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Contains("void Bar(", await GetCurrentTextAsync());
    }

    [Fact]
    public void RenameSymbol_UnsupportedProjectDoesNotReferenceRenamedProject_NoWarning()
    {
        Assert.Empty(RenameSymbolCommand.GetProjectsWithReferencesNotUpdated(_workspace.CurrentSolution, [_document.Project]));
    }

    [Fact]
    public void RenameSymbol_UnsupportedProjectReferencesRenamedProject_Warning()
    {
        ProjectId directId = AddProject("D", LanguageNames.FSharp, "D.fs", "module D", _document.Project.Id).Project.Id;
        ProjectId transitiveId = AddProject("E", LanguageNames.FSharp, "E.fs", "module E", directId).Project.Id;

        Assert.Equal(
            new ProjectId[] { directId, transitiveId },
            RenameSymbolCommand.GetProjectsWithReferencesNotUpdated(_workspace.CurrentSolution, [_document.Project]).Select(f => f.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SymbolRenamer_Solution(bool projects)
    {
        Solution solution = _workspace.CurrentSolution;

        var options = new SymbolRenamerOptions();
        options.IgnoredCompilerDiagnosticIds.Add("CS0168");

        await ((projects)
            ? SymbolRenamer.RenameSymbolsAsync(solution.Projects, f => f.Name == "Foo", _ => "Bar", options)
            : SymbolRenamer.RenameSymbolsAsync(solution, f => f.Name == "Foo", _ => "Bar", options));

        Assert.Contains("void Bar(", await GetCurrentTextAsync());
    }

    [Fact]
    public async Task GenerateDoc_Project()
    {
        CommandResult result = await CreateGenerateDocCommand().ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Empty(Directory.GetDirectories(_directoryPath));
    }

    [Fact]
    public async Task GenerateDoc_Solution()
    {
        CommandResult result = await CreateGenerateDocCommand().ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.True(File.Exists(Path.Combine(_directoryPath, "N", "C", "README.md")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LinesOfCode_Project(bool logical)
    {
        LinesOfCodeCommandResult result = await CreateLinesOfCodeCommand(logical).ExecuteAsync(_fsharpProject);

        Assert.Equal(CommandStatus.Fail, result.Status);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LinesOfCode_Solution(bool logical)
    {
        MSBuildWorkspaceCommand<LinesOfCodeCommandResult> command = CreateLinesOfCodeCommand(logical);

        LinesOfCodeCommandResult expected = await command.ExecuteAsync(_document.Project);
        LinesOfCodeCommandResult result = await command.ExecuteAsync(_workspace.CurrentSolution);

        Assert.Equal(CommandStatus.Success, result.Status);
        Assert.Equal(6, result.Metrics.TotalLineCount);
        Assert.Equal(expected.Metrics, result.Metrics);
    }

    private Document AddProject(string name, string language, string fileName, string source, ProjectId referencedProjectId = null)
    {
        bool isCSharp = language == LanguageNames.CSharp;

        Project project = _workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            language,
            filePath: Path.Combine(_directoryPath, name + ((isCSharp) ? ".csproj" : ".fsproj")),
            compilationOptions: (isCSharp) ? new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary) : null,
            projectReferences: (referencedProjectId is not null) ? [new ProjectReference(referencedProjectId)] : [],
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        return _workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(project.Id),
            fileName,
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source.ReplaceLineEndings()), VersionStamp.Create())),
            filePath: Path.Combine(_directoryPath, fileName)));
    }

    private async Task<string> GetCurrentTextAsync()
    {
        SourceText text = await _workspace.CurrentSolution.GetDocument(_document.Id).GetTextAsync();

        return text.ToString();
    }

    private static AnalyzeCommand CreateAnalyzeCommand()
    {
        return new(
            new AnalyzeCommandLineOptions() { AnalyzerAssemblies = Array.Empty<string>() },
            DiagnosticSeverity.Info,
            _projectFilter,
            fileSystemFilter: null);
    }

    private static FixCommand CreateFixCommand()
    {
        return new(
            new FixCommandLineOptions() { AnalyzerAssemblies = Array.Empty<string>(), BatchSize = -1, Format = true, MaxIterations = -1 },
            severityLevel: CodeFixerOptions.Default.SeverityLevel,
            diagnosticFixMap: [],
            diagnosticFixerMap: [],
            fixAllScope: Microsoft.CodeAnalysis.CodeFixes.FixAllScope.Project,
            projectFilter: _projectFilter,
            fileSystemFilter: null);
    }

    private static FormatCommand CreateFormatCommand()
    {
        return new(new FormatCommandLineOptions(), _projectFilter, fileSystemFilter: null);
    }

    private static SpellcheckCommand CreateSpellcheckCommand()
    {
        return new(
            new SpellcheckCommandLineOptions() { DryRun = true, MinWordLength = 3, MaxWordLength = int.MaxValue },
            projectFilter: _projectFilter,
            fileSystemFilter: null,
            spellingData: new SpellingData(WordList.Default, WordList.Default, FixList.Empty),
            visibility: Visibility.Public,
            scopeFilter: SpellingScopeFilter.All);
    }

    private async Task<string> ListSymbolsAsync(ProjectOrSolution projectOrSolution, bool documentation)
    {
        string outputPath = Path.Combine(_directoryPath, "symbols.txt");

        var command = new ListSymbolsCommand(
            new ListSymbolsCommandLineOptions()
            {
                Documentation = documentation,
                ExternalAssemblies = Array.Empty<string>(),
                IndentChars = "  ",
                Output = new string[] { outputPath },
            },
            symbolFilterOptions: new SymbolFilterOptions(),
            wrapListOptions: WrapListOptions.None,
            layout: SymbolDefinitionListLayout.NamespaceList,
            ignoredParts: SymbolDefinitionPartFilter.None,
            projectFilter: _projectFilter,
            fileSystemFilter: null);

        CommandResult result = await command.ExecuteAsync(projectOrSolution);

        Assert.Equal(CommandStatus.Success, result.Status);

        return File.ReadAllText(outputPath);
    }

    private static FindSymbolCommand CreateFindSymbolCommand()
    {
        return new(
            new FindSymbolCommandLineOptions() { Remove = true, Unused = true },
            new SymbolFinderOptions(unused: true),
            projectFilter: _projectFilter,
            fileSystemFilter: null);
    }

    private static RenameSymbolCommand CreateRenameSymbolCommand()
    {
        return new(
            new RenameSymbolCommandLineOptions(),
            projectFilter: _projectFilter,
            fileSystemFilter: null,
            scopeFilter: RenameScopeFilter.All,
            errorResolution: CliCompilationErrorResolution.None,
            ignoredCompilerDiagnostics: null,
            codeContext: -1,
            predicate: symbol => symbol.Name == "Foo",
            getNewName: _ => "Bar");
    }

    private GenerateDocCommand CreateGenerateDocCommand()
    {
        return new(
            new GenerateDocCommandLineOptions() { Heading = "API", Output = _directoryPath, NoDelete = true, MaxDerivedTypes = 5 },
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
            documentationHost: DocumentationHost.GitHub,
            filesLayout: FilesLayout.Hierarchical,
            groupByCommonNamespace: false,
            inheritanceStyle: InheritanceStyle.Horizontal,
            projectFilter: _projectFilter,
            fileSystemFilter: null);
    }

    private static MSBuildWorkspaceCommand<LinesOfCodeCommandResult> CreateLinesOfCodeCommand(bool logical)
    {
        return (logical)
            ? new LogicalLinesOfCodeCommand(new LogicalLinesOfCodeCommandLineOptions(), _projectFilter, fileSystemFilter: null)
            : new PhysicalLinesOfCodeCommand(new PhysicalLinesOfCodeCommandLineOptions(), _projectFilter, fileSystemFilter: null);
    }
}
