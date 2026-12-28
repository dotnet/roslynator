// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Roslynator.Metadata;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Compares configuration with a list of rules. Source code is not analyzed.
/// </summary>
internal sealed class RulesAuditor
{
    private readonly RulesConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of <see cref="RulesAuditor"/>.
    /// </summary>
    /// <param name="configuration">Configuration of rules in audited projects.</param>
    public RulesAuditor(RulesConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<ImmutableArray<RuleIssue>> GetIssuesAsync(CancellationToken cancellationToken = default)
    {
        var issues = new List<RuleIssue>();

        foreach (ConfigFile file in _configuration.Files)
        {
            issues.AddRange(GetRulesWithoutAnalyzer(file));
            issues.AddRange(GetDuplicateKeys(file));
            issues.AddRange(GetInvalidEntries(file));
        }

        issues.AddRange(GetIneffectiveOptions());

        foreach (RuleState rule in _configuration.Rules.Where(f => f.ProjectsWithoutRequiredOption.Count > 0 || f.ProjectsWithUndecidedOption.Count > 0))
        {
            // The rule can be enabled by default, which is not a decision of a user.
            bool isUndecided = rule.ProjectsWithoutRequiredOption.Count == 0;
            HashSet<string> projects = (isUndecided) ? rule.ProjectsWithUndecidedOption : rule.ProjectsWithoutRequiredOption;

            IEnumerable<string> options = rule.RequiredOptions.Select(f => $"{f} = {RoslynatorRules.Options[f].DefaultValuePlaceholder}");

            issues.Add(new RuleIssue(
                (isUndecided) ? RuleIssueKind.UndecidedOption : RuleIssueKind.MissingRequiredOption,
                rule.Descriptor.Id,
                $"Rule is enabled but it does nothing without option {string.Join(" or ", options)} ({JoinProjects(projects)})"));
        }

        foreach (KeyValuePair<(string Id1, string Id2), RuleConflict> kvp in _configuration.Conflicts)
        {
            issues.Add(new RuleIssue(
                RuleIssueKind.ConflictingRules,
                kvp.Key.Id1,
                $"Rule contradicts {kvp.Key.Id2} ({_configuration.GetTitle(kvp.Key.Id2)}) and both are enabled ({JoinProjects(kvp.Value.Projects)})")
            {
                ConflictingRuleId = kvp.Key.Id2,
            });
        }

        // Rules that will be enabled because of their option are already reported.
        ImmutableHashSet<string> reportedIds = issues
            .SelectMany(f => f.Edits)
            .Select(f => f.EnabledRuleId)
            .Where(f => f is not null)
            .ToImmutableHashSet();

        foreach (RuleState rule in _configuration.Rules)
        {
            string id = rule.Descriptor.Id;

            if (rule.Descriptor.IsEnabledByDefault
                || !rule.IsUnconfigured
                || (rule.Metadata is not null && RoslynatorRules.IsRemoved(rule.Metadata))
                || reportedIds.Contains(id))
            {
                continue;
            }

            if (rule.IsConfigured)
            {
                issues.Add(new RuleIssue(RuleIssueKind.PartiallyConfiguredRule, id, $"{_configuration.GetTitle(id)} ({GetConfiguredFiles(id)})"));
            }
            else
            {
                issues.Add(new RuleIssue(RuleIssueKind.UndecidedRule, id, _configuration.GetTitle(id)));
            }
        }

        issues = issues.ConvertAll(f => RemoveForbiddenEdits(f, _configuration));

        return (await RemoveOverridingEditsAsync(issues, cancellationToken))
            .OrderBy(f => f.Kind)
            .ThenBy(f => f.FilePath, StringComparer.Ordinal)
            .ThenBy(f => f.LineIndex)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    internal static RuleIssue RemoveForbiddenEdits(RuleIssue issue, RulesConfiguration configuration)
    {
        if (issue.Edits.IsEmpty)
            return issue;

        if (!issue.Edits.All(f => configuration.IsInRepository(f.FilePath)))
        {
            return issue with
            {
                Edits = ImmutableArray<ConfigFileEdit>.Empty,
                Message = issue.Message + ". The file is outside of the repository so it has to be changed manually",
            };
        }

        // Overridden line has no effect so it can be removed regardless of who uses the file.
        if (issue.Kind == RuleIssueKind.DuplicateKey)
            return issue;

        foreach (string path in issue.Edits.Select(f => f.FilePath).Distinct())
        {
            ImmutableArray<string> projects = configuration.GetOtherProjects(path);

            if (projects.Any())
            {
                return issue with
                {
                    Edits = ImmutableArray<ConfigFileEdit>.Empty,
                    Restriction = $"File '{configuration.GetDisplayPath(path)}' can be also used by projects that are not audited or not restored ({RulesConfiguration.Join(projects.Select(f => Path.GetFileNameWithoutExtension(f)).ToList())}), so rules cannot be automatically configured or removed in it.",
                };
            }

            // Removed rule does not depend on source files.
            if (issue.Kind != RuleIssueKind.RuleWithoutAnalyzer
                && configuration.HasExcludedSourceFiles(path))
            {
                return issue with
                {
                    Edits = ImmutableArray<ConfigFileEdit>.Empty,
                    Restriction = $"File '{configuration.GetDisplayPath(path)}' is also used by source files that are not audited, so rules cannot be automatically configured in it.",
                };
            }
        }

        return issue;
    }

    // A rule is not enabled if it would change severity that is already configured for a source file.
    private async Task<IEnumerable<RuleIssue>> RemoveOverridingEditsAsync(List<RuleIssue> issues, CancellationToken cancellationToken)
    {
        List<ConfigFileEdit> edits = issues
            .Where(f => f.Kind == RuleIssueKind.IneffectiveOption)
            .SelectMany(f => f.Edits)
            .ToList();

        if (edits.Count == 0)
            return issues;

        ILookup<string, string> overrides = await ProjectConfigEditor.FindOverridesAsync(_configuration.Projects, _configuration, edits, cancellationToken);

        return issues.Select(issue =>
        {
            if (issue.Kind != RuleIssueKind.IneffectiveOption
                || !issue.Edits.Any(f => overrides.Contains(f.RuleId)))
            {
                return issue;
            }

            return issue with
            {
                Edits = issue.Edits.RemoveAll(f => overrides.Contains(f.RuleId)),
                Message = issue.Message + ". Enabling it here would override its severity that is already configured for some files",
            };
        });
    }

    private IEnumerable<RuleIssue> GetRulesWithoutAnalyzer(ConfigFile file)
    {
        foreach (ConfigEntry entry in file.Entries.Where(f => IsRuleWithoutAnalyzer(f)))
        {
            string message;

            // Unknown id can be a typo, so it is not known what should be done with the entry.
            var canRemove = false;

            if (RoslynatorRules.Analyzers.TryGetValue(entry.RuleId, out AnalyzerMetadata metadata))
            {
                message = metadata.Title;

                if (!string.IsNullOrEmpty(metadata.ObsoleteMessage))
                    message += $" ({metadata.ObsoleteMessage})";

                canRemove = true;
            }
            else
            {
                message = "Unknown id, check that it is correct";
            }

            yield return new RuleIssue(RuleIssueKind.RuleWithoutAnalyzer, entry.RuleId, message, file.Path, entry.LineIndex)
            {
                Edits = (canRemove) ? [ConfigFileEdit.RemoveLine(file.Path, entry.LineIndex)] : [],
            };
        }
    }

    // An existing rule is ignored because its package just does not have to be referenced.
    // The entry still has an effect if a project uses older version of analyzers.
    private bool IsRuleWithoutAnalyzer(ConfigEntry entry)
    {
        return entry.RuleId is not null
            && RoslynatorRules.HasRoslynatorPrefix(entry.RuleId)
            && !_configuration.TryGetRule(entry.RuleId, out _)
            && (!RoslynatorRules.Analyzers.TryGetValue(entry.RuleId, out AnalyzerMetadata metadata)
                || RoslynatorRules.IsRemoved(metadata));
    }

    private IEnumerable<RuleIssue> GetDuplicateKeys(ConfigFile file)
    {
        foreach (IGrouping<(string, string), ConfigEntry> grouping in GetActiveEntries(file)
            // Valid value is never removed in favor of an invalid one.
            .Where(f => !file.IsOutsideSection(f) && !RoslynatorRules.IsInvalid(f))
            .GroupBy(f => (f.Section, f.Key)))
        {
            ConfigEntry last = grouping.Last();

            foreach (ConfigEntry entry in grouping.Where(f => f != last))
            {
                yield return new RuleIssue(
                    RuleIssueKind.DuplicateKey,
                    null,
                    $"{entry.Key} is overridden on line {last.LineIndex + 1}",
                    file.Path,
                    entry.LineIndex)
                {
                    Edits = ImmutableArray.Create(ConfigFileEdit.RemoveLine(file.Path, entry.LineIndex)),
                };
            }
        }
    }

    private IEnumerable<RuleIssue> GetInvalidEntries(ConfigFile file)
    {
        foreach (ConfigEntry entry in GetActiveEntries(file))
        {
            if (file.IsOutsideSection(entry))
            {
                yield return new RuleIssue(
                    RuleIssueKind.EntryOutsideSection,
                    null,
                    $"{entry.Key} has no effect because it is not in a section such as [*.cs]",
                    file.Path,
                    entry.LineIndex);
            }
            else if (!RoslynatorRules.IsInvalid(entry))
            {
                continue;
            }
            else if (entry.RuleId is not null)
            {
                yield return new RuleIssue(
                    RuleIssueKind.InvalidSeverity,
                    null,
                    $"{entry.Key} has invalid value '{entry.Value}'. Allowed values are {string.Join("|", RoslynatorRules.Severities)}",
                    file.Path,
                    entry.LineIndex);
            }
            else
            {
                yield return new RuleIssue(
                    RuleIssueKind.InvalidOptionValue,
                    null,
                    $"{entry.Key} has invalid value '{entry.Value}'. Allowed values are {RoslynatorRules.Options[entry.Key].DefaultValuePlaceholder}",
                    file.Path,
                    entry.LineIndex);
            }
        }
    }

    private IEnumerable<ConfigEntry> GetActiveEntries(ConfigFile file)
    {
        return file.Entries.Where(f => ((f.RuleId is not null)
            ? RoslynatorRules.IsRoslynatorId(f.RuleId)
            : f.Key.StartsWith("roslynator_", StringComparison.Ordinal))
            && !IsRuleWithoutAnalyzer(f));
    }

    private IEnumerable<RuleIssue> GetIneffectiveOptions()
    {
        foreach (KeyValuePair<string, Dictionary<ConfigSection, HashSet<string>>> kvp in _configuration.IneffectiveOptions)
        {
            string key = kvp.Key;

            List<(RuleState Rule, bool IsRequired)> rules = _configuration.Rules
                .Where(f => f.Metadata?.ConfigOptions.Any(option => option.Key == key) == true)
                .Select(f => (f, f.RequiredOptions.Contains(key)))
                .ToList();

            // The rule is enabled only for a part of source files on purpose.
            if (rules.Any(f => f.Rule.IsEffective))
                continue;

            List<string> ids = rules.Where(f => f.IsRequired).Select(f => f.Rule.Descriptor.Id).ToList();

            // Rule that requires another option would do nothing.
            if (ids.Count == 0
                && rules.Count == 1
                && rules[0].Rule.RequiredOptions.IsEmpty)
            {
                ids.Add(rules[0].Rule.Descriptor.Id);
            }

            // Entry with invalid value would override the new one.
            ids.RemoveAll(id => _configuration.HasInvalidEntry(_configuration.GetRule(id)));

            string message = $"{key} is set but {string.Join(", ", rules.Select(f => f.Rule.Descriptor.Id))} is not enabled";

            foreach (ConfigSection section in RulesConfiguration.GetCoveringSections(kvp.Value))
            {
                ConfigFile file = section.File;
                ConfigEntry entry = file.Entries.Last(f => f.Section == section.Name && f.Key == key);

                yield return new RuleIssue(RuleIssueKind.IneffectiveOption, null, message, file.Path, entry.LineIndex)
                {
                    Edits = ids.Select(id => ConfigFileEdit.AddSeverity(file.Path, section.Name, id, "suggestion")).ToImmutableArray(),
                };
            }
        }
    }

    private string GetConfiguredFiles(string id)
    {
        return $"configured only in {_configuration.GetConfiguredFiles(id) ?? "some of the projects"}";
    }

    private static string JoinProjects(HashSet<string> names)
    {
        return $"{((names.Count == 1) ? "project" : "projects")} {RulesConfiguration.Join(names)}";
    }
}
