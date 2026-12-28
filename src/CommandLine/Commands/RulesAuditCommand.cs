// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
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

internal class RulesAuditCommand : MSBuildWorkspaceCommand<RulesAuditCommandResult>
{
    public RulesAuditCommand(RulesAuditCommandLineOptions options, in ProjectFilter projectFilter, FileSystemFilter fileSystemFilter)
        : base(projectFilter, fileSystemFilter)
    {
        Options = options;
    }

    public RulesAuditCommandLineOptions Options { get; }

    public override async Task<RulesAuditCommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        IEnumerable<AnalyzerAssembly> analyzerAssemblies = Options.AnalyzerAssemblies
            .SelectMany(path => AnalyzerAssemblyLoader.LoadFrom(path, loadFixers: false).Select(info => info.AnalyzerAssembly));

        var analyzerLoader = new AnalyzerLoader(
            analyzerAssemblies,
            new CodeAnalyzerOptions(ignoreAnalyzerReferences: Options.IgnoreAnalyzerReferences));

        string filePath = (projectOrSolution.IsProject)
            ? projectOrSolution.AsProject().FilePath
            : projectOrSolution.AsSolution().FilePath;

        string rootDirectoryPath = Path.GetDirectoryName(filePath);

        WriteLine($"Audit '{filePath}'", ConsoleColors.Cyan, Verbosity.Minimal);

        var auditor = new RulesAuditor(rootDirectoryPath, FileSystemFilter);

        foreach (Project project in FilterProjects(projectOrSolution))
        {
            await auditor.AddProjectAsync(
                project,
                analyzerLoader.GetAnalyzers(project).SelectMany(f => f.SupportedDiagnostics),
                isComplete: ProjectLoadChecker.IsLoadedAndRestored(project),
                cancellationToken);
        }

        if (!auditor.HasRules)
        {
            WriteLine("No Roslynator analyzers found. Reference them as NuGet packages or use option '--analyzer-assemblies'.", Colors.Message_Warning, Verbosity.Quiet);
            return new RulesAuditCommandResult(CommandStatus.Fail, []);
        }

        ImmutableArray<RuleIssue> issues = auditor.GetIssues();

        WriteIssues(issues, auditor);
        WriteRestrictions(issues);
        WriteUnknownRules(auditor.UnknownRules);

        int fixedCount = 0;

        if (Options.Fix)
        {
            FixIssues(issues, auditor);
            fixedCount = issues.Count(f => f.Edits.Any());
        }

        WriteSummary(issues, fixedCount);

        CommandStatus status = (Options.FailOnIssues && issues.Any(f => !f.IsUndecided && (!Options.Fix || f.Edits.IsEmpty)))
            ? CommandStatus.NotSuccess
            : CommandStatus.Success;

        return new RulesAuditCommandResult(status, issues);
    }

    private static void WriteIssues(ImmutableArray<RuleIssue> issues, RulesAuditor auditor)
    {
        foreach (IGrouping<RuleIssueKind, RuleIssue> grouping in issues.GroupBy(f => f.Kind))
        {
            WriteLine(Verbosity.Normal);
            WriteLine($"{GetHeading(grouping.Key)} ({grouping.Count()}):", ConsoleColors.Yellow, Verbosity.Normal);

            foreach (RuleIssue issue in grouping)
            {
                var text = "  ";

                if (issue.FilePath is not null)
                    text += $"{auditor.GetDisplayPath(issue.FilePath)}({issue.LineIndex + 1}): ";

                if (issue.RuleId is not null)
                    text += $"{issue.RuleId} ";

                WriteLine(text + issue.Message, Verbosity.Normal);
            }
        }
    }

    private static string GetHeading(RuleIssueKind kind)
    {
        return kind switch
        {
            RuleIssueKind.RuleWithoutAnalyzer => "Configured rules with no matching analyzer",
            RuleIssueKind.DuplicateKey => "Duplicate keys",
            RuleIssueKind.EntryOutsideSection => "Entries outside of a section",
            RuleIssueKind.InvalidSeverity => "Invalid severities",
            RuleIssueKind.InvalidOptionValue => "Invalid option values",
            RuleIssueKind.IneffectiveOption => "Options of disabled rules",
            RuleIssueKind.MissingRequiredOption => "Missing required options",
            RuleIssueKind.ConflictingRules => "Conflicting rules",
            RuleIssueKind.UndecidedOption => "Rules enabled by default, required option not configured",
            RuleIssueKind.PartiallyConfiguredRule => "Rules disabled by default, configured only for some files",
            RuleIssueKind.UndecidedRule => "Rules disabled by default, not configured",
            _ => throw new InvalidOperationException($"Unknown enum value '{kind}'."),
        };
    }

    private static void WriteRestrictions(ImmutableArray<RuleIssue> issues)
    {
        foreach (string restriction in issues
            .Select(f => f.Restriction)
            .Where(f => f is not null)
            .Distinct())
        {
            WriteLine(Verbosity.Normal);
            WriteLine(restriction, Colors.Message_Warning, Verbosity.Normal);
        }
    }

    private static void WriteUnknownRules(IEnumerable<string> ids)
    {
        if (ids.Any())
        {
            WriteLine(Verbosity.Normal);
            WriteLine($"Update the command-line tool to audit options of newer rules: {string.Join(", ", ids)}", Colors.Message_Warning, Verbosity.Normal);
        }
    }

    private static void FixIssues(ImmutableArray<RuleIssue> issues, RulesAuditor auditor)
    {
        foreach (IGrouping<string, ConfigFileEdit> grouping in issues.SelectMany(f => f.Edits).GroupBy(f => f.FilePath))
        {
            ConfigFile.Update(grouping.Key, grouping);

            WriteLine(Verbosity.Normal);
            WriteLine($"Updated '{auditor.GetDisplayPath(grouping.Key)}'", ConsoleColors.Green, Verbosity.Normal);

            foreach (string id in grouping
                .Select(f => f.EnabledRuleId)
                .Where(f => f is not null)
                .Distinct()
                .OrderBy(f => f, StringComparer.Ordinal))
            {
                WriteLine($"  Enabled {id}", Verbosity.Normal);
            }

            int removedCount = grouping.Count(f => f.EnabledRuleId is null);

            if (removedCount > 0)
                WriteLine($"  Removed {removedCount} {((removedCount == 1) ? "line" : "lines")}", Verbosity.Normal);
        }
    }

    private static void WriteSummary(ImmutableArray<RuleIssue> issues, int fixedCount)
    {
        int fixableCount = issues.Count(f => f.Edits.Any());

        int undecidedCount = issues.Count(f => f.IsUndecided);
        int issueCount = issues.Length - undecidedCount;

        string text = $"{issueCount} {((issueCount == 1) ? "issue" : "issues")} found";

        if (fixedCount > 0)
        {
            text += $", {fixedCount} fixed";
        }
        else if (fixableCount > 0)
        {
            text += $", {fixableCount} can be fixed with '--fix'";
        }

        WriteLine(Verbosity.Minimal);
        WriteLine(text, ConsoleColors.Green, Verbosity.Minimal);

        if (undecidedCount > 0)
        {
            WriteLine($"{undecidedCount} {((undecidedCount == 1) ? "rule" : "rules")} not fully configured", ConsoleColors.Green, Verbosity.Minimal);
            WriteLine("Configure a rule or set its severity to 'none' to exclude it from the audit.", Verbosity.Normal);
        }
    }
}
