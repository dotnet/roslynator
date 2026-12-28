// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class ProjectLoadWarningsTests : IDisposable
{
    private const string SdkProject = "<Project Sdk=\"Microsoft.NET.Sdk\" />";

    private const string PackageWarning = "Package 'X' 1.0.0 has a known high severity vulnerability";

    private readonly string _directoryPath = Directory.CreateTempSubdirectory("roslynator").FullName;

    private readonly AdhocWorkspace _workspace = new();

    private readonly HashSet<string> _processedMessages = [];

    public void Dispose()
    {
        _workspace.Dispose();
        Directory.Delete(_directoryPath, recursive: true);
    }

    [Theory]
    [InlineData("Project file not found: 'A.csproj'")]
    [InlineData("Msbuild failed when processing the file 'B.csproj' with message: The SDK 'X' specified could not be found.")]
    [InlineData("Msbuild failed when processing the file 'B.csproj' with message: The referenced project C.vcxproj does not exist.")]
    [InlineData("Unknown failure")]
    public void LoadFailure_IsReportedOnce(string message)
    {
        Assert.Equal(new[] { message }, GetLoadFailures(message, message));
    }

    [Theory]
    [InlineData("sqlproj")]
    [InlineData("vcxproj")]
    [InlineData("shproj")]
    public void LoadFailure_UnsupportedProjectType_IsNotReported(string extension)
    {
        Assert.Empty(GetLoadFailures($"Cannot open project 'A.{extension}' because the file extension '.{extension}' is not associated with a language."));
    }

    [Fact]
    public void LoadFailure_WorkspaceWarning_IsNotReported()
    {
        var diagnostic = new WorkspaceDiagnostic(WorkspaceDiagnosticKind.Warning, "Found project reference without a matching metadata reference: A.csproj");

        Assert.Empty(ProjectLoadWarnings.GetLoadFailures(new[] { diagnostic }, Array.Empty<Project>(), []));
    }

    [Theory]
    [InlineData("Warning", 0)]
    [InlineData("Error", 1)]
    public void LoadFailure_MessageFromNuGet_IsReportedOnlyIfError(string level, int expectedCount)
    {
        Project project = AddProject("A", SdkProject);
        WriteFile("A/obj/project.assets.json", $$"""{ "logs": [{ "level": "{{level}}", "message": "{{PackageWarning}}" }] }""");

        string message = $"Msbuild failed when processing the file '{project.FilePath}' with message: {PackageWarning}";

        Assert.Equal(expectedCount, GetLoadFailures(message).Length);
    }

    // Diagnostics of the workspace are not cleared when another project is opened.
    [Fact]
    public void LoadFailure_AnotherProjectIsOpened_IsNotReportedAgain()
    {
        Project project = AddProject("A", SdkProject);
        WriteFile("A/obj/project.assets.json", $$"""{ "logs": [{ "level": "Warning", "message": "{{PackageWarning}}" }] }""");

        string packageWarning = $"Msbuild failed when processing the file '{project.FilePath}' with message: {PackageWarning}";
        const string failure = "Project file not found: 'C.csproj'";

        Assert.Equal(new[] { failure }, GetLoadFailures(packageWarning, failure));

        _workspace.ClearSolution();
        AddProject("B", SdkProject);

        Assert.Empty(GetLoadFailures(packageWarning, failure));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{ \"logs\": {} }")]
    [InlineData("{ \"logs\": [1, null, {}] }")]
    public void LoadFailure_InvalidAssetsFile_IsReported(string content)
    {
        Project project = AddProject("A", SdkProject);
        WriteFile("A/obj/project.assets.json", content);

        Assert.Single(GetLoadFailures($"Msbuild failed when processing the file '{project.FilePath}' with message: {PackageWarning}"));
    }

    [Theory]
    [InlineData(SdkProject)]
    [InlineData("<Project><Sdk Name=\"Microsoft.NET.Sdk\" /></Project>")]
    [InlineData("<Project><Import Project=\"Sdk.props\" Sdk=\"Microsoft.NET.Sdk\" /></Project>")]
    public void NotRestored_IsReported(string content)
    {
        AddProject("A", content);

        Assert.EndsWith("Projects: A", GetNotRestoredMessage());
    }

    [Fact]
    public void NotRestored_MultipleTargetFrameworks_IsReportedOnce()
    {
        AddProject("A", SdkProject, "A/obj/Debug/net10.0/A.dll");
        AddProject("A", SdkProject, "A/obj/Debug/net9.0/A.dll");

        Assert.EndsWith("Projects: A", GetNotRestoredMessage());
    }

    [Fact]
    public void NotRestored_ManyProjects_ListIsShortened()
    {
        foreach (int number in Enumerable.Range(10, 12))
            AddProject($"A{number}", SdkProject);

        Assert.EndsWith("Projects: A10, A11, A12, A13, A14, A15, A16, A17, A18, A19 and 2 more", GetNotRestoredMessage());
    }

    [Theory]
    [InlineData("A/obj/Debug/net10.0/A.dll", "A/obj")]
    [InlineData("artifacts/obj/A/debug/A.dll", "artifacts/obj/A")]
    [InlineData("custom/Debug/net10.0/A.dll", "custom")]
    [InlineData("intermediate/A.dll", "A/obj")]
    public void Restored_IsNotReported(string assemblyPath, string assetsDirectoryPath)
    {
        AddProject("A", SdkProject, assemblyPath);
        WriteFile($"{assetsDirectoryPath}/project.assets.json", "{}");

        Assert.Null(GetNotRestoredMessage());
    }

    [Fact]
    public void NotSdkStyleProject_IsNotReported()
    {
        AddProject("A", "<Project xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\" />");

        Assert.Null(GetNotRestoredMessage());
    }

    [Fact]
    public void NotLoadedProject_IsNotReportedAsNotRestored()
    {
        AddProject("A", SdkProject, assemblyPath: null);

        Assert.Null(GetNotRestoredMessage());
    }

    private string[] GetLoadFailures(params string[] messages)
    {
        return ProjectLoadWarnings.GetLoadFailures(
            messages.Select(f => new WorkspaceDiagnostic(WorkspaceDiagnosticKind.Failure, f)),
            _workspace.CurrentSolution.Projects,
            _processedMessages)
            .ToArray();
    }

    private string GetNotRestoredMessage()
    {
        return ProjectLoadWarnings.GetNotRestoredMessage(_workspace.CurrentSolution.Projects);
    }

    private Project AddProject(string name, string content)
        => AddProject(name, content, $"{name}/obj/Debug/net10.0/{name}.dll");

    private Project AddProject(string name, string content, string assemblyPath)
    {
        string filePath = WriteFile($"{name}/{name}.csproj", content);

        var outputInfo = default(CompilationOutputInfo);

        if (assemblyPath is not null)
            outputInfo = outputInfo.WithAssemblyPath(Path.Combine(_directoryPath, assemblyPath));

        return _workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: filePath)
            .WithCompilationOutputInfo(outputInfo));
    }

    private string WriteFile(string relativePath, string content)
    {
        string path = Path.Combine(_directoryPath, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, content);

        return path;
    }
}
