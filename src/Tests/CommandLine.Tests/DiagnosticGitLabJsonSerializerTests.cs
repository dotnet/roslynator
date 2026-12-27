// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Diagnostics.Telemetry;
using Microsoft.CodeAnalysis.Text;
using Newtonsoft.Json.Linq;
using Roslynator.CommandLine.Json;
using Roslynator.Diagnostics;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class DiagnosticGitLabJsonSerializerTests
{
    private static readonly string _root = Path.Combine(Path.GetTempPath(), "Root");

#pragma warning disable RS2008 // Enable analyzer release tracking
    private static readonly DiagnosticDescriptor _descriptor = new("X0001", "Title", "Message", "Category", DiagnosticSeverity.Warning, isEnabledByDefault: true);
#pragma warning restore RS2008

    [Fact]
    public static void FileInRootDirectory_RelativePath()
    {
        Assert.Equal(["A/C.cs"], GetPaths(CreateResult(_root, Path.Combine(_root, "A", "C.cs"))));
    }

    [Fact]
    public static void FileInSiblingDirectoryWithSamePrefix_AbsolutePath()
    {
        string filePath = Path.Combine(_root, "App.Shared", "C.cs");

        Assert.Equal([filePath.Replace('\\', '/')], GetPaths(CreateResult(Path.Combine(_root, "App"), filePath)));
    }

    [Fact]
    public static void NotRootedPath_NotChanged()
    {
        Assert.Equal(["Template.tt"], GetPaths(CreateResult(_root, "Template.tt")));
    }

    [Fact]
    public static void MultipleProjects_PathsRelativeToCommonDirectory()
    {
        JArray issues = Serialize(
            CreateResult(Path.Combine(_root, "App"), Path.Combine(_root, "App", "C.cs")),
            CreateResult(Path.Combine(_root, "App.Shared"), Path.Combine(_root, "App.Shared", "C.cs")));

        Assert.Equal(["App/C.cs", "App.Shared/C.cs"], GetPaths(issues));
        Assert.NotEqual((string)issues[0]["fingerprint"], (string)issues[1]["fingerprint"]);
    }

    [Fact]
    public static void SolutionAndNestedProject_PathsRelativeToSolution()
    {
        Assert.Equal(
            ["A/C.cs", "B/C.cs"],
            GetPaths(
                CreateResult(Path.Combine(_root, "A"), Path.Combine(_root, "A", "C.cs")),
                CreateResult(_root, Path.Combine(_root, "B", "C.cs"))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public static async Task AnalyzeCommand_RootDirectoryIsSolutionDirectory(bool useFilter)
    {
        using var workspace = new AdhocWorkspace();

        ProjectId projectId = ProjectId.CreateNewId();

        Solution solution = workspace
            .AddSolution(SolutionInfo.Create(SolutionId.CreateNewId(), VersionStamp.Create(), Path.Combine(_root, "T.sln")))
            .AddProject(ProjectInfo.Create(
                projectId,
                VersionStamp.Create(),
                "A",
                "A",
                LanguageNames.CSharp,
                filePath: Path.Combine(_root, "A", "A.csproj"),
                compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
                metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]))
            .AddDocument(
                DocumentId.CreateNewId(projectId),
                "C.cs",
                SourceText.From("class C { void M() { int x; } }"),
                filePath: Path.Combine(_root, "A", "C.cs"));

        FileSystemFilter filter = null;

        if (useFilter)
        {
            filter = FileSystemFilter.CreateOrDefault([], ["Other/**"]);
            filter.RootDirectoryPath = _root;
        }

        var command = new AnalyzeCommand(
            new AnalyzeCommandLineOptions() { AnalyzerAssemblies = Array.Empty<string>(), IgnoreAnalyzerReferences = true },
            DiagnosticSeverity.Info,
            new ProjectFilter(null, null, null, null, null),
            filter);

        AnalyzeCommandResult result = await command.ExecuteAsync(solution);

        Assert.Equal(["A/C.cs"], GetPaths(result));
    }

    private static AnalyzeCommandResult CreateResult(string rootDirectoryPath, string filePath)
    {
        var diagnostic = new DiagnosticInfo(
            _descriptor,
            new FileLinePositionSpan(filePath, new LinePosition(0, 0), new LinePosition(0, 1)),
            DiagnosticSeverity.Warning);

        var analysisResult = new ProjectAnalysisResult(
            default,
            [],
            [diagnostic],
            ImmutableDictionary<DiagnosticAnalyzer, AnalyzerTelemetryInfo>.Empty);

        return new AnalyzeCommandResult(CommandStatus.NotSuccess, [analysisResult], rootDirectoryPath);
    }

    private static IEnumerable<string> GetPaths(params AnalyzeCommandResult[] results)
    {
        return GetPaths(Serialize(results));
    }

    private static IEnumerable<string> GetPaths(JArray issues)
    {
        return issues.Select(f => (string)f["location"]["path"]);
    }

    private static JArray Serialize(params AnalyzeCommandResult[] results)
    {
        string filePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

        try
        {
            DiagnosticGitLabJsonSerializer.Serialize(results, filePath);

            return JArray.Parse(File.ReadAllText(filePath));
        }
        finally
        {
            File.Delete(filePath);
        }
    }
}
