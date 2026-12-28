// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CommandLine.Rules;
using Roslynator.CSharp.Analysis;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class RulesConfigureCommandTests : IDisposable
{
    private const string Config = "root = true\n[*.cs]\nindent_size = 4\n";

    private readonly AdhocWorkspace _workspace = new();
    private readonly string _directoryPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    public RulesConfigureCommandTests()
    {
        Directory.CreateDirectory(Path.Combine(_directoryPath, ".git"));
        WriteFile(".editorconfig", Config);
    }

    public void Dispose()
    {
        _workspace.Dispose();
        Directory.Delete(_directoryPath, recursive: true);
    }

    [Fact]
    public async Task FileIsUpdated()
    {
        Assert.Equal(CommandStatus.Success, await ExecuteAsync(CreateProject()));
        Assert.Contains("dotnet_diagnostic.RCS1056.severity = suggestion", ReadConfig());
    }

    [Fact]
    public async Task DryRun_FileIsNotUpdated()
    {
        Assert.Equal(CommandStatus.Success, await ExecuteAsync(CreateProject(), new RulesConfigureCommandLineOptions() { DryRun = true }));
        Assert.Equal(Config, ReadConfig());
    }

    [Fact]
    public async Task ConfigFileIsUsedByOtherProject_FileIsUpdated()
    {
        WriteFile("B/B.csproj", "");

        Assert.Equal(CommandStatus.Success, await ExecuteAsync(CreateProject()));
        Assert.Contains("dotnet_diagnostic.RCS1056.severity = suggestion", ReadConfig());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoConfigFile_FileIsCreatedInRepositoryRoot(bool dryRun)
    {
        string path = Path.Combine(_directoryPath, ".editorconfig");
        File.Delete(path);

        Assert.Equal(CommandStatus.Success, await ExecuteAsync(CreateProject(hasConfig: false), new RulesConfigureCommandLineOptions() { DryRun = dryRun }));
        Assert.Equal(!dryRun, File.Exists(path));

        if (!dryRun)
            Assert.Contains("[*.cs]\n", ReadConfig().Replace("\r\n", "\n"));
    }

    [Fact]
    public async Task ConfigFileIsNotAppliedToAllFiles_FileIsNotCreated()
    {
        File.Delete(Path.Combine(_directoryPath, ".editorconfig"));

        Project project = CreateProject(hasConfig: false)
            .AddDocument("C3.cs", "class C3 { }", filePath: WriteFile("A/Sub/C3.cs", "class C3 { }"))
            .Project
            .AddAnalyzerConfigDocument(".editorconfig", SourceText.From(Config), filePath: WriteFile("A/Sub/.editorconfig", Config))
            .Project;

        Assert.Equal(CommandStatus.Fail, await ExecuteAsync(project));
        Assert.False(File.Exists(Path.Combine(_directoryPath, ".editorconfig")));
    }

    [Fact]
    public async Task ConfigFileOfProject_IsCreated()
    {
        WriteFile("B/B.csproj", "");
        Project project = CreateProject();
        string path = Path.Combine(_directoryPath, "A", ".editorconfig");

        Assert.Equal(CommandStatus.Success, await ExecuteAsync(project, new RulesConfigureCommandLineOptions() { ConfigFile = path }));
        Assert.Contains("dotnet_diagnostic.RCS1056.severity = suggestion", File.ReadAllText(path));
        Assert.Equal(Config, ReadConfig());
    }

    private static async Task<CommandStatus> ExecuteAsync(
        Project project,
        RulesConfigureCommandLineOptions options = null)
    {
        options ??= new RulesConfigureCommandLineOptions();
        options.AnalyzerAssemblies = new string[] { typeof(RemoveBracesAnalyzer).Assembly.Location };
        options.IgnoreAnalyzerReferences = true;

        var command = new RulesConfigureCommand(options, RulesConfigureMode.Suggest, RuleSeverity.Suggestion, default, fileSystemFilter: null);

        return (await command.ExecuteAsync(new ProjectOrSolution(project))).Status;
    }

    private Project CreateProject(bool hasConfig = true)
    {
        string projectPath = WriteFile("A/A.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");

        WriteFile("A/obj/project.assets.json", "{}");

        ProjectId projectId = ProjectId.CreateNewId();

        Solution solution = _workspace.CurrentSolution
            .AddProject(ProjectInfo.Create(projectId, VersionStamp.Create(), "A", "A", LanguageNames.CSharp, filePath: projectPath)
                .WithCompilationOutputInfo(default(CompilationOutputInfo).WithAssemblyPath(Path.Combine(_directoryPath, "A/obj/Debug/A.dll"))))
            .AddDocument(DocumentId.CreateNewId(projectId), "C1.cs", "class C1 { }", filePath: WriteFile("A/C1.cs", "class C1 { }"))
            .AddDocument(DocumentId.CreateNewId(projectId), "C2.cs", "class C2 { }", filePath: WriteFile("A/C2.cs", "class C2 { }"));

        if (hasConfig)
            solution = solution.AddAnalyzerConfigDocument(DocumentId.CreateNewId(projectId), ".editorconfig", SourceText.From(Config), filePath: Path.Combine(_directoryPath, ".editorconfig"));

        return solution.GetProject(projectId);
    }

    private string ReadConfig() => File.ReadAllText(Path.Combine(_directoryPath, ".editorconfig"));

    private string WriteFile(string relativePath, string content)
    {
        string path = Path.GetFullPath(Path.Combine(_directoryPath, relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, content);

        return path;
    }
}
