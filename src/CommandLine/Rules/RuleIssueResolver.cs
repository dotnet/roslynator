// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Finds edits for issues that cannot be fixed without analyzing source code.
/// </summary>
internal sealed class RuleIssueResolver
{
    private readonly RulesConfiguration _configuration;
    private readonly RuleTrialRunner _runner;
    private readonly IReadOnlyList<Project> _projects;
    private readonly Func<IEnumerable<Project>, Task<RulesConfiguration>> _loadConfiguration;

    public RuleIssueResolver(
        RulesConfiguration configuration,
        RuleTrialRunner runner,
        IReadOnlyList<Project> projects,
        Func<IEnumerable<Project>, Task<RulesConfiguration>> loadConfiguration)
    {
        _configuration = configuration;
        _runner = runner;
        _projects = projects;
        _loadConfiguration = loadConfiguration;
    }

    public static bool RequiresAnalysis(RuleIssue issue)
    {
        return issue.Edits.IsEmpty
            && issue.Kind is (RuleIssueKind.MissingRequiredOption or RuleIssueKind.ConflictingRules);
    }

    public async Task<ImmutableArray<RuleIssue>> ResolveAsync(ImmutableArray<RuleIssue> issues, CancellationToken cancellationToken = default)
    {
        Dictionary<string, OptionValueFindings> optionValues = await _runner.TryOptionValuesAsync(
            issues
                .Where(f => f.Kind == RuleIssueKind.MissingRequiredOption)
                .Select(f => _configuration.GetRule(f.RuleId))
                .ToList(),
            f2 => GetFilesWithoutOption(f2),
            cancellationToken);

        ILookup<string, Finding> findings = await _runner.RunAsync(
            issues
                .Where(f => f.Kind == RuleIssueKind.ConflictingRules)
                .SelectMany(f => new[] { f.RuleId, f.ConflictingRuleId })
                .Distinct()
                .ToList(),
            ImmutableDictionary<string, string>.Empty,
            cancellationToken);

        ImmutableArray<RuleIssue> newIssues = issues
            .Select(issue =>
            {
                return issue.Kind switch
                {
                    RuleIssueKind.MissingRequiredOption => ResolveMissingOption(issue, optionValues[issue.RuleId]),
                    RuleIssueKind.ConflictingRules => ResolveConflict(issue, findings),
                    _ => issue,
                };
            })
            .ToImmutableArray();

        return await RemoveIncorrectEditsAsync(newIssues, cancellationToken);
    }

    private static List<string> GetFilesWithoutOption(RuleState rule)
    {
        return rule.EffectiveFiles.Where(f => rule.FilesWithoutRequiredOption.Contains(f) && !rule.UnconfiguredFiles.Contains(f)).ToList();
    }

    private RuleIssue ResolveMissingOption(RuleIssue issue, OptionValueFindings findings)
    {
        if (_runner.FailedRules.Contains(issue.RuleId))
            return AddReason(issue, "The value cannot be chosen because the analyzer failed");

        string value = findings.GetPrevailingValue();

        if (value is null)
        {
            return AddReason(
                issue,
                (findings.TotalCount == 0)
                    ? "Choose the value manually, there is no code the rule applies to"
                    : $"Choose the value manually, the code does not follow one style (places to change: {string.Join(", ", findings.Counts.Select(f => $"{f.Value} {f.Count}"))})");
        }

        List<string> files = GetFilesWithoutOption(_configuration.GetRule(issue.RuleId));
        Dictionary<ConfigSection, HashSet<string>> sections = _configuration.GetSeveritySections(issue.RuleId, files);

        List<ConfigFileEdit> edits = RulesConfiguration.GetCoveringSections(sections)
            .Select(f => ConfigFileEdit.AddEntry(f.File.Path, f.Name, findings.OptionKey, value))
            .ToList();

        // The rule is configured elsewhere, for example in a project file.
        if (files.Except(sections.SelectMany(f => f.Value)).Any())
        {
            ImmutableArray<string> paths = _configuration.FindCommonConfigFiles();

            if (paths.Length != 1)
                return AddReason(issue, $"Add {findings.OptionKey} = {value} manually, there is not exactly one .editorconfig that applies to all source files");

            string path = paths[0];

            edits.Add(ConfigFileEdit.AddEntry(path, _configuration.GetCommonSection(path), findings.OptionKey, value));
        }

        return SetEdits(issue, edits, $"Set {findings.OptionKey} = {value}");
    }

    private RuleIssue ResolveConflict(RuleIssue issue, ILookup<string, Finding> findings)
    {
        string id1 = issue.RuleId;
        string id2 = issue.ConflictingRuleId;

        if (_runner.FailedRules.Contains(id1)
            || _runner.FailedRules.Contains(id2))
        {
            return AddReason(issue, "The rule to keep cannot be chosen because an analyzer failed");
        }

        HashSet<string> files = _configuration.Conflicts[(id1, id2)].Files;
        int count1 = findings[id1].Count(f => files.Contains(f.FilePath));
        int count2 = findings[id2].Count(f => files.Contains(f.FilePath));

        if (!OptionValueFindings.IsPrevailing(Math.Min(count1, count2), count1 + count2))
        {
            return AddReason(
                issue,
                (count1 + count2 == 0)
                    ? "Disable one of them manually, there is no code they apply to"
                    : $"Disable one of them manually, the code does not follow one style (places to change: {id1} {count1}, {id2} {count2})");
        }

        (string keptId, string disabledId) = (count1 < count2) ? (id1, id2) : (id2, id1);

        // Disable the rule where it is enabled, unless it is enabled also in files where there is no conflict.
        // Otherwise disable it only where the other rule is enabled.
        bool isSubset = _configuration.GetRule(disabledId).EffectiveFiles.IsSubsetOf(files);
        Dictionary<ConfigSection, HashSet<string>> sections = _configuration.GetSeveritySections((isSubset) ? disabledId : keptId, files);

        if (sections.Count == 0)
            sections = _configuration.GetSeveritySections((isSubset) ? keptId : disabledId, files);

        return SetEdits(issue, sections.Keys.Select(f => DisableRule(f, disabledId)), $"Keep {keptId} and disable {disabledId}");
    }

    private static ConfigFileEdit DisableRule(ConfigSection section, string id)
    {
        ConfigEntry entry = section.File.Entries.LastOrDefault(f => f.Section == section.Name && f.RuleId == id);

        return (entry is not null)
            ? ConfigFileEdit.SetValue(section.File.Path, entry.LineIndex, "none")
            : ConfigFileEdit.AddSeverity(section.File.Path, section.Name, id, "none");
    }

    private RuleIssue SetEdits(RuleIssue issue, IEnumerable<ConfigFileEdit> edits, string description)
    {
        return RulesAuditor.RemoveForbiddenEdits(
            issue with { Edits = edits.ToImmutableArray(), Message = $"{issue.Message}. {description}" },
            _configuration);
    }

    private static RuleIssue AddReason(RuleIssue issue, string reason)
    {
        return issue with { Message = $"{issue.Message}. {reason}" };
    }

    // An edit does not have to be sufficient, for example if the rule is configured in a project file, or it can affect also other files.
    private async Task<ImmutableArray<RuleIssue>> RemoveIncorrectEditsAsync(ImmutableArray<RuleIssue> issues, CancellationToken cancellationToken)
    {
        List<ConfigFileEdit> edits = issues.SelectMany(f => f.Edits).ToList();

        if (edits.Count == 0)
            return issues;

        ILookup<string, string> overrides = await ProjectConfigEditor.FindOverridesAsync(_projects, _configuration, edits, cancellationToken);
        RulesConfiguration newConfiguration = await _loadConfiguration(ProjectConfigEditor.ApplyEdits(_projects, _configuration, edits));

        return issues
            .Select(issue =>
            {
                if (issue.Edits.IsEmpty
                    || issue.Kind is not (RuleIssueKind.MissingRequiredOption or RuleIssueKind.ConflictingRules))
                {
                    return issue;
                }

                bool isFixed = (issue.Kind == RuleIssueKind.ConflictingRules)
                    ? !newConfiguration.Conflicts.ContainsKey((issue.RuleId, issue.ConflictingRuleId))
                    : newConfiguration.GetRule(issue.RuleId).ProjectsWithoutRequiredOption.Count == 0;

                if (isFixed
                    && !issue.Edits.Any(f => OverridesOtherFiles(issue, f, overrides)))
                {
                    return issue;
                }

                return AddReason(issue with { Edits = ImmutableArray<ConfigFileEdit>.Empty }, "It has to be done manually because the rule is configured in more places");
            })
            .ToImmutableArray();
    }

    // A rule can be disabled only in files where it contradicts the other rule.
    private bool OverridesOtherFiles(RuleIssue issue, ConfigFileEdit edit, ILookup<string, string> overrides)
    {
        return (issue.Kind == RuleIssueKind.ConflictingRules)
            ? overrides[_configuration.GetRuleId(edit)].Except(_configuration.Conflicts[(issue.RuleId, issue.ConflictingRuleId)].Files).Any()
            : overrides.Contains(edit.Key);
    }
}
