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

    [Fact]
    public async Task NoConfigFile_FileIsNotCreated()
    {
        string path = Path.Combine(_directoryPath, ".editorconfig");
        File.Delete(path);

        Assert.Equal(CommandStatus.Fail, await ExecuteAsync(CreateProject(hasConfig: false)));
        Assert.Equal(CommandStatus.Fail, await ExecuteAsync(CreateProject(hasConfig: false), new RulesConfigureCommandLineOptions() { ConfigFile = path }));
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("A/.editorconfig", false)]
    [InlineData("A/Sub/.editorconfig", true)]
    public async Task MoreConfigFiles_FileHasToApplyToAllSourceFiles(string configFile, bool isUpdated)
    {
        const string config = "[*.cs]\nindent_size = 2\n";

        Project project = CreateProject()
            .AddDocument("C3.cs", "class C3 { }", filePath: WriteFile("A/Sub/C3.cs", "class C3 { }"))
            .Project
            .AddAnalyzerConfigDocument(".editorconfig", SourceText.From(config), filePath: WriteFile(configFile, config))
            .Project;

        Assert.Equal((isUpdated) ? CommandStatus.Success : CommandStatus.Fail, await ExecuteAsync(project));
        Assert.Equal(isUpdated, ReadConfig() != Config);

        // File specified by a user is always used
        string path = Path.Combine(_directoryPath, ".editorconfig");

        if (!isUpdated)
            Assert.Equal(CommandStatus.Success, await ExecuteAsync(project, new RulesConfigureCommandLineOptions() { ConfigFile = path }));

        Assert.NotEqual(Config, ReadConfig());
    }

    [Theory]
    [InlineData("A/.editorconfig", null)]
    [InlineData("B/.editorconfig", "B/.editorconfig")]
    public async Task ConfigFileIsNotUsed_NothingIsChanged(string configFile, string existingFile)
    {
        Project project = CreateProject();

        if (existingFile is not null)
            WriteFile(existingFile, Config);

        string path = Path.Combine(_directoryPath, configFile);

        Assert.Equal(CommandStatus.Fail, await ExecuteAsync(project, new RulesConfigureCommandLineOptions() { ConfigFile = path }));
        Assert.Equal(existingFile is not null, File.Exists(path));
        Assert.Equal(Config, ReadConfig());
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public async Task MaxDiagnostics_RuleIsEnabledIfLimitIsNotExceeded(int? maxDiagnostics, bool isEnabled)
    {
        const string source = "using A = C1; using B = C2; class C3 { }";

        Project project = CreateProject()
            .AddDocument("C3.cs", source, filePath: WriteFile("A/C3.cs", source))
            .Project;

        Assert.Equal(CommandStatus.Success, await ExecuteAsync(project, new RulesConfigureCommandLineOptions() { MaxDiagnostics = maxDiagnostics }));
        Assert.Equal(isEnabled, ReadConfig().Contains("dotnet_diagnostic.RCS1056.severity = suggestion"));
    }

    [Theory]
    [InlineData(null, false, true)]
    [InlineData(null, true, true)]
    [InlineData(0, false, true)]
    [InlineData(10, false, true)]
    [InlineData(-1, false, false)]
    [InlineData(-1, true, false)]
    [InlineData(0, true, false)]
    [InlineData(10, true, false)]
    public void MaxDiagnostics_IsValidated(int? value, bool all, bool expected)
    {
        var options = new RulesConfigureCommandLineOptions() { MaxDiagnostics = value };

        Assert.Equal(expected, options.VerifyMaxDiagnostics((all) ? RulesConfigureMode.All : RulesConfigureMode.Suggest));
    }

    [Theory]
    [InlineData(0, "Existing code does not comply with the rule")]
    [InlineData(1, "The rule reports more than 1 diagnostic in existing code")]
    [InlineData(10, "The rule reports more than 10 diagnostics in existing code")]
    public void MaxDiagnostics_IsUsedInReason(int maxDiagnostics, string expected)
    {
        Assert.Equal(expected, RulesConfigureCommand.GetReason(RuleDecisionKind.HasFindings, maxDiagnostics));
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
