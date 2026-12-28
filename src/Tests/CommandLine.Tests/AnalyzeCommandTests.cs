// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class AnalyzeCommandTests : IDisposable
{
    private const string Source = "class C { void M() { } }";

    private const string SourceWithDiagnostic = "class C { void M() { int unused; } }";

    private readonly string _directoryPath = Directory.CreateTempSubdirectory("roslynator").FullName;

    private string OutputPath => Path.Combine(_directoryPath, "report");

    public void Dispose() => Directory.Delete(_directoryPath, recursive: true);

    [Theory]
    [InlineData(null)]
    [InlineData("xml")]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public async Task Project_NoDiagnostics_WritesEmptyReport(string format)
    {
        using var workspace = new AdhocWorkspace();
        Project project = AddProject(workspace, Source);

        await AnalyzeAsync(format, project);

        Assert.Equal(0, CountDiagnostics(format));
    }

    [Theory]
    [InlineData("xml")]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public async Task Project_NoDiagnostics_OverwritesPreviousReport(string format)
    {
        using var workspace = new AdhocWorkspace();
        Project project = AddProject(workspace, SourceWithDiagnostic);

        await AnalyzeAsync(format, project);

        Assert.Equal(1, CountDiagnostics(format));

        Document document = project.Documents.Single().WithText(SourceText.From(Source));

        await AnalyzeAsync(format, document.Project);

        Assert.Equal(0, CountDiagnostics(format));
    }

    [Theory]
    [InlineData("xml")]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public async Task Solution_NoProjects_WritesEmptyReport(string format)
    {
        using var workspace = new AdhocWorkspace();

        await AnalyzeAsync(format, workspace.CurrentSolution);

        Assert.Equal(0, CountDiagnostics(format));
    }

    [Theory]
    [InlineData("xml")]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public async Task Solution_AllProjectsFilteredOut_WritesEmptyReport(string format)
    {
        using var workspace = new AdhocWorkspace();
        Project project = AddProject(workspace, SourceWithDiagnostic);

        await AnalyzeAsync(format, project.Solution, ignoredProject: project.Name);

        Assert.Equal(0, CountDiagnostics(format));
    }

    [Theory]
    [InlineData("xml")]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public void NoResults_WritesEmptyReport(string format)
    {
        CreateCommand(format).WriteReport([], CommandStatus.Success);

        Assert.Equal(0, CountDiagnostics(format));
    }

    [Fact]
    public async Task LoadFailed_NoDiagnostics_DoesNotWriteReport()
    {
        using var workspace = new AdhocWorkspace();
        Project project = AddProject(workspace, Source);

        await AnalyzeAsync("xml", project, status: CommandStatus.Fail);

        Assert.False(File.Exists(OutputPath));
    }

    [Fact]
    public async Task LoadFailed_Diagnostics_WritesReport()
    {
        using var workspace = new AdhocWorkspace();
        Project project = AddProject(workspace, SourceWithDiagnostic);

        await AnalyzeAsync("xml", project, status: CommandStatus.Fail);

        Assert.Equal(1, CountDiagnostics("xml"));
    }

    private int CountDiagnostics(string format)
    {
        string content = File.ReadAllText(OutputPath);

        switch (format)
        {
            case "gitlab":
                return JArray.Parse(content).Count;
            case "sarif":
                JToken run = Assert.Single((JArray)JObject.Parse(content)["runs"]);
                Assert.NotNull(run["tool"]);
                return ((JArray)run["results"]).Count;
            default:
                XElement root = XDocument.Parse(content).Root;
                Assert.Equal("Roslynator", root.Name.LocalName);
                XElement codeAnalysis = root.Element("CodeAnalysis");
                Assert.NotNull(codeAnalysis.Element("Summary"));
                return codeAnalysis.Element("Projects").Descendants("Diagnostic").Count();
        }
    }

    private static Project AddProject(AdhocWorkspace workspace, string source)
    {
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: "A.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        return workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(project.Id),
            "Test.cs",
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
            filePath: Path.Combine(Path.GetTempPath(), "Test.cs")))
            .Project;
    }

    private async Task AnalyzeAsync(
        string format,
        ProjectOrSolution projectOrSolution,
        string ignoredProject = null,
        CommandStatus? status = null)
    {
        TestAnalyzeCommand command = CreateCommand(format, ignoredProject);

        AnalyzeCommandResult result = await command.ExecuteAsync(projectOrSolution);

        command.WriteReport([result], status ?? result.Status);
    }

    private TestAnalyzeCommand CreateCommand(string format, string ignoredProject = null)
    {
        var options = new AnalyzeCommandLineOptions()
        {
            AnalyzerAssemblies = Array.Empty<string>(),
            Output = OutputPath,
            OutputFormat = format,
        };

        var projectFilter = new ProjectFilter(
            null,
            null,
            null,
            (ignoredProject is not null) ? new[] { ignoredProject } : null,
            null);

        return new TestAnalyzeCommand(options, projectFilter);
    }

    private sealed class TestAnalyzeCommand(AnalyzeCommandLineOptions options, ProjectFilter projectFilter)
        : AnalyzeCommand(options, DiagnosticSeverity.Info, projectFilter, fileSystemFilter: null)
    {
        public void WriteReport(IList<AnalyzeCommandResult> results, CommandStatus status)
            => ProcessResults(results, status);
    }
}
