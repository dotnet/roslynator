// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rules;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

internal class RulesAuditCommand : RulesCommand<RulesAuditCommandResult>
{
    public RulesAuditCommand(RulesAuditCommandLineOptions options, in ProjectFilter projectFilter, FileSystemFilter fileSystemFilter)
        : base(options, projectFilter, fileSystemFilter)
    {
        Options = options;
    }

    public RulesAuditCommandLineOptions Options { get; }

    public override async Task<RulesAuditCommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        WriteLine($"Audit '{GetFilePath(projectOrSolution)}'", ConsoleColors.Cyan, Verbosity.Minimal);

        List<Project> projects = GetProjects(projectOrSolution).ToList();
        RulesConfiguration configuration = await LoadConfigurationAsync(projectOrSolution, projects, cancellationToken);

        if (configuration.Rules.Count == 0)
        {
            WriteNoAnalyzers();
            return new RulesAuditCommandResult(CommandStatus.Fail, []);
        }

        ImmutableArray<RuleIssue> issues = await new RulesAuditor(configuration).GetIssuesAsync(cancellationToken);

        if (Options.Fix
            && issues.Any(f => RuleIssueResolver.RequiresAnalysis(f)))
        {
            WriteLine("Analyze code to decide how to fix missing options and conflicting rules...", Verbosity.Minimal);

            var resolver = new RuleIssueResolver(
                configuration,
                new RuleTrialRunner(projects, configuration, f2 => CreateAnalyzerLoader(f2)),
                projects,
                newProjects => LoadConfigurationAsync(projectOrSolution, newProjects, cancellationToken));

            issues = await resolver.ResolveAsync(issues, cancellationToken);
        }

        WriteIssues(issues, configuration);
        WriteRestrictions(issues);
        WriteUnknownRules(configuration.UnknownRules);

        int fixedCount = 0;

        if (Options.Fix)
        {
            FixIssues(issues, configuration);
            fixedCount = issues.Count(f => f.Edits.Any());
        }

        WriteSummary(issues, fixedCount);

        CommandStatus status = (Options.FailOnIssues && issues.Any(f => !f.IsUndecided && (!Options.Fix || f.Edits.IsEmpty)))
            ? CommandStatus.NotSuccess
            : CommandStatus.Success;

        return new RulesAuditCommandResult(status, issues);
    }

    private static void WriteIssues(ImmutableArray<RuleIssue> issues, RulesConfiguration configuration)
    {
        foreach (IGrouping<RuleIssueKind, RuleIssue> grouping in issues.GroupBy(f => f.Kind))
        {
            WriteLine(Verbosity.Normal);
            WriteLine($"{GetHeading(grouping.Key)} ({grouping.Count()}):", ConsoleColors.Yellow, Verbosity.Normal);

            foreach (RuleIssue issue in grouping)
            {
                var text = "  ";

                if (issue.FilePath is not null)
                    text += $"{configuration.GetDisplayPath(issue.FilePath)}({issue.LineIndex + 1}): ";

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

    private static void FixIssues(ImmutableArray<RuleIssue> issues, RulesConfiguration configuration)
    {
        List<IGrouping<string, ConfigFileEdit>> groupings = issues.SelectMany(f => f.Edits).GroupBy(f => f.FilePath).ToList();

        // Either all files are updated or none of them.
        foreach (IGrouping<string, ConfigFileEdit> grouping in groupings)
            ConfigFile.VerifyNotChanged(grouping.Key, configuration.FindConfigFile(grouping.Key));

        foreach (IGrouping<string, ConfigFileEdit> grouping in groupings)
        {
            ConfigFile.Update(grouping.Key, grouping, configuration.FindConfigFile(grouping.Key));

            WriteLine(Verbosity.Normal);
            WriteLine($"Updated '{configuration.GetDisplayPath(grouping.Key)}'", ConsoleColors.Green, Verbosity.Normal);

            foreach (string id in grouping
                .Select(f => f.EnabledRuleId)
                .Where(f => f is not null)
                .Distinct()
                .OrderBy(f => f, StringComparer.Ordinal))
            {
                WriteLine($"  Enabled {id}", Verbosity.Normal);
            }

            foreach (string text in grouping
                .Where(f => f.Key is not null && f.EnabledRuleId is null)
                .Select(f => $"  Added {f.Key} = {f.Value}")
                .Distinct())
            {
                WriteLine(text, Verbosity.Normal);
            }

            int changedCount = grouping.Where(f => f.Key is null && f.Value is not null).Select(f => f.LineIndex).Distinct().Count();

            if (changedCount > 0)
                WriteLine($"  Changed {FormatCount(changedCount, "line", "lines")}", Verbosity.Normal);

            int removedCount = grouping.Count(f => f.Key is null && f.Value is null);

            if (removedCount > 0)
                WriteLine($"  Removed {FormatCount(removedCount, "line", "lines")}", Verbosity.Normal);
        }
    }

    private void WriteSummary(ImmutableArray<RuleIssue> issues, int fixedCount)
    {
        int fixableCount = issues.Count(f => f.Edits.Any());

        int undecidedCount = issues.Count(f => f.IsUndecided);
        int issueCount = issues.Length - undecidedCount;

        string text = $"{FormatCount(issueCount, "issue", "issues")} found";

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

        int analysisCount = issues.Count(f => RuleIssueResolver.RequiresAnalysis(f));

        if (!Options.Fix
            && analysisCount > 0)
        {
            WriteLine($"Use '--fix' to analyze code and try to fix {FormatCount(analysisCount, "missing option or conflict", "missing options or conflicts")}.", Verbosity.Normal);
        }

        if (undecidedCount > 0)
        {
            WriteLine($"{FormatCount(undecidedCount, "rule", "rules")} not fully configured", ConsoleColors.Green, Verbosity.Minimal);
            WriteLine("Run 'roslynator rules configure' to enable rules that existing code complies with.", Verbosity.Normal);
            WriteLine("Configure a rule or set its severity to 'none' to exclude it from the audit.", Verbosity.Normal);
        }
    }
}
