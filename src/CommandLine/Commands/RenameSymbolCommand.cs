// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rename;
using Roslynator.Rename;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

internal class RenameSymbolCommand : MSBuildWorkspaceCommand<RenameSymbolCommandResult>
{
    public RenameSymbolCommand(
        RenameSymbolCommandLineOptions options,
        in ProjectFilter projectFilter,
        FileSystemFilter fileSystemFilter,
        RenameScopeFilter scopeFilter,
        CliCompilationErrorResolution errorResolution,
        IEnumerable<string> ignoredCompilerDiagnostics,
        int codeContext,
        Func<ISymbol, bool> predicate,
        Func<ISymbol, string> getNewName) : base(projectFilter, fileSystemFilter)
    {
        Options = options;
        ScopeFilter = scopeFilter;
        ErrorResolution = errorResolution;
        IgnoredCompilerDiagnostics = ignoredCompilerDiagnostics;
        CodeContext = codeContext;
        Predicate = predicate;
        GetNewName = getNewName;
    }

    public RenameSymbolCommandLineOptions Options { get; }

    public RenameScopeFilter ScopeFilter { get; }

    public CliCompilationErrorResolution ErrorResolution { get; }

    public IEnumerable<string> IgnoredCompilerDiagnostics { get; }

    public int CodeContext { get; }

    public Func<ISymbol, bool> Predicate { get; }

    public Func<ISymbol, string> GetNewName { get; }

    public override async Task<RenameSymbolCommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        SymbolRenameState renamer = null;

        if (projectOrSolution.IsProject)
        {
            Project project = projectOrSolution.AsProject();

            if (!IsProjectSupported(project))
                return new RenameSymbolCommandResult(CommandStatus.Success);

            Solution solution = project.Solution;

            WarnAboutReferencesNotUpdated(solution, [project]);

            renamer = GetSymbolRenamer(solution);

            WriteLine($"Analyze '{project.Name}'", ConsoleColors.Cyan, Verbosity.Minimal);

            Stopwatch stopwatch = Stopwatch.StartNew();

            await renamer.RenameSymbolsAsync(project, cancellationToken);

            stopwatch.Stop();

            LogHelpers.WriteElapsedTime($"Analyzed project '{project.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);
        }
        else
        {
            Solution solution = projectOrSolution.AsSolution();

            ImmutableArray<Project> projects = solution.Projects
                .Where(p => IsMatch(p) && IsProjectSupported(p))
                .ToImmutableArray();

            WarnAboutReferencesNotUpdated(solution, projects);

            renamer = GetSymbolRenamer(solution);

            await renamer.RenameSymbolsAsync(projects, cancellationToken);
        }

        return new RenameSymbolCommandResult(CommandStatus.Success);

        SymbolRenameState GetSymbolRenamer(Solution solution)
        {
            var options = new SymbolRenamerOptions()
            {
                SkipTypes = (ScopeFilter & RenameScopeFilter.Type) == 0,
                SkipMembers = (ScopeFilter & RenameScopeFilter.Member) == 0,
                SkipLocals = (ScopeFilter & RenameScopeFilter.Local) == 0,
                IncludeGeneratedCode = Options.IncludeGeneratedCode,
                DryRun = Options.DryRun,
                FileSystemFilter = FileSystemFilter,
            };

            if (IgnoredCompilerDiagnostics is not null)
            {
                foreach (string id in IgnoredCompilerDiagnostics)
                    options.IgnoredCompilerDiagnosticIds.Add(id);
            }

            return new CliSymbolRenameState(
                solution,
                predicate: Predicate,
                getNewName: GetNewName,
                ask: Options.Ask,
                interactive: Options.Interactive,
                codeContext: -1,
                errorResolution: ErrorResolution,
                userDialog: new ConsoleDialog(ConsoleDialogDefinition.Default, "    "),
                options: options);
        }
    }

    private void WarnAboutReferencesNotUpdated(Solution solution, IEnumerable<Project> renamedProjects)
    {
        // Local symbol cannot be referenced from another project.
        if ((ScopeFilter & (RenameScopeFilter.Type | RenameScopeFilter.Member)) == 0)
            return;

        foreach (Project project in GetProjectsWithReferencesNotUpdated(solution, renamedProjects))
        {
            WriteLine(
                $"References to renamed symbols will not be updated in '{project.Name}', language '{project.Language}' is not supported",
                Colors.Message_Warning,
                Verbosity.Minimal);
        }
    }

    /// <summary>
    /// Returns projects that can reference symbols from renamed projects but cannot be searched for references (F# project).
    /// </summary>
    internal static ImmutableArray<Project> GetProjectsWithReferencesNotUpdated(Solution solution, IEnumerable<Project> renamedProjects)
    {
        ProjectDependencyGraph dependencyGraph = solution.GetProjectDependencyGraph();

        ImmutableHashSet<ProjectId> renamedProjectIds = renamedProjects.Select(f => f.Id).ToImmutableHashSet();

        return solution.Projects
            .Where(f => !f.SupportsCompilation
                && dependencyGraph.GetProjectsThatThisProjectTransitivelyDependsOn(f.Id).Any(id => renamedProjectIds.Contains(id)))
            .ToImmutableArray();
    }
}
