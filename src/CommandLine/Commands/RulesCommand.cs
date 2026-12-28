// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rules;
using Roslynator.Diagnostics;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

/// <summary>
/// Base class for commands that work with configuration of Roslynator analyzers.
/// </summary>
internal abstract class RulesCommand<TCommandResult> : MSBuildWorkspaceCommand<TCommandResult> where TCommandResult : CommandResult
{
    private readonly RulesCommandLineOptions _options;
    private ImmutableArray<AnalyzerAssembly> _analyzerAssemblies;

    protected RulesCommand(RulesCommandLineOptions options, in ProjectFilter projectFilter, FileSystemFilter fileSystemFilter)
        : base(projectFilter, fileSystemFilter)
    {
        _options = options;
    }

    protected static string GetFilePath(ProjectOrSolution projectOrSolution)
    {
        return (projectOrSolution.IsProject)
            ? projectOrSolution.AsProject().FilePath
            : projectOrSolution.AsSolution().FilePath;
    }

    /// <summary>
    /// Gets projects to process. Project with multiple target frameworks is returned once for each of them.
    /// </summary>
    protected IEnumerable<Project> GetProjects(ProjectOrSolution projectOrSolution)
    {
        IEnumerable<Project> projects = FilterProjects(projectOrSolution);

        return (projectOrSolution.IsProject)
            ? projects.SelectMany(project => project.Solution.Projects.Where(f => f.FilePath == project.FilePath))
            : projects;
    }

    protected AnalyzerLoader CreateAnalyzerLoader(IEnumerable<string> ruleIds = null)
    {
        if (_analyzerAssemblies.IsDefault)
        {
            _analyzerAssemblies = _options.AnalyzerAssemblies
                .SelectMany(path => AnalyzerAssemblyLoader.LoadFrom(path, loadFixers: false).Select(info => info.AnalyzerAssembly))
                .ToImmutableArray();
        }

        return new AnalyzerLoader(
            _analyzerAssemblies,
            new CodeAnalyzerOptions(ignoreAnalyzerReferences: _options.IgnoreAnalyzerReferences, supportedDiagnosticIds: ruleIds));
    }

    protected async Task<RulesConfiguration> LoadConfigurationAsync(
        ProjectOrSolution projectOrSolution,
        IEnumerable<Project> projects,
        CancellationToken cancellationToken)
    {
        AnalyzerLoader analyzerLoader = CreateAnalyzerLoader();
        var configuration = new RulesConfiguration(Path.GetDirectoryName(GetFilePath(projectOrSolution)), FileSystemFilter);

        foreach (Project project in projects)
        {
            await configuration.AddProjectAsync(
                project,
                analyzerLoader.GetAnalyzers(project).SelectMany(f => f.SupportedDiagnostics),
                isComplete: ProjectLoadChecker.IsLoadedAndRestored(project),
                cancellationToken);
        }

        return configuration;
    }

    protected static void WriteNoAnalyzers()
    {
        WriteLine("No Roslynator analyzers found. Reference them as NuGet packages or use option '--analyzer-assemblies'.", Colors.Message_Warning, Verbosity.Quiet);
    }

    /// <summary>
    /// Informs a user that a changed config file is used also by projects that were not checked.
    /// </summary>
    protected static void WriteOtherProjects(string configFilePath, RulesConfiguration configuration)
    {
        ImmutableArray<string> projects = configuration.GetOtherProjects(configFilePath);

        if (projects.IsEmpty)
            return;

        WriteLine(Verbosity.Normal);
        WriteLine($"Note: '{configuration.GetDisplayPath(configFilePath)}' also applies to {FormatCount(projects.Length, "project that was", "projects that were")} not checked", Verbosity.Normal);

        foreach (string path in projects)
            WriteLine($"  {configuration.GetDisplayPath(path)}", Verbosity.Detailed);
    }

    protected static void WriteUnknownRules(IEnumerable<string> ids)
    {
        if (ids.Any())
        {
            WriteLine(Verbosity.Normal);
            WriteLine($"Rules skipped because they are newer than the command-line tool, update the tool: {string.Join(", ", ids)}", Colors.Message_Warning, Verbosity.Normal);
        }
    }

    protected static string FormatCount(int count, string singular, string plural)
    {
        return $"{count} {((count == 1) ? singular : plural)}";
    }
}
