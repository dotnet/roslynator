// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Decides which rules should be enabled according to existing code. Only rules without configured severity are considered.
/// </summary>
internal sealed class RulesConfigurator
{
    private readonly RulesConfiguration _configuration;
    private readonly RuleTrialRunner _runner;
    private readonly RulesConfigureMode _mode;
    private readonly int _maxDiagnostics;

    /// <summary>
    /// Initializes a new instance of <see cref="RulesConfigurator"/>.
    /// </summary>
    /// <param name="configuration">Configuration of rules in analyzed projects.</param>
    /// <param name="runner">Runs rules on existing code.</param>
    /// <param name="mode">Defines which rules should be enabled.</param>
    /// <param name="maxDiagnostics">Maximum number of findings of each rule in <see cref="RulesConfigureMode.Suggest"/> mode. Findings in files for which a value of an option is selected are not counted.</param>
    public RulesConfigurator(RulesConfiguration configuration, RuleTrialRunner runner, RulesConfigureMode mode, int maxDiagnostics = 0)
    {
        _configuration = configuration;
        _runner = runner;
        _mode = mode;
        _maxDiagnostics = maxDiagnostics;
    }

    /// <summary>
    /// Gets rules that do nothing in some files and there is no severity that would say it is on purpose.
    /// </summary>
    public static IEnumerable<RuleState> GetUndecidedRules(RulesConfiguration configuration)
    {
        return configuration.Rules
            .Where(f => f.Metadata is not null
                && !RoslynatorRules.IsRemoved(f.Metadata)
                && f.IsUnconfigured
                && (!f.Descriptor.IsEnabledByDefault
                    || f.UnconfiguredFiles.Any(path => f.EffectiveFiles.Contains(path) && f.FilesWithoutRequiredOption.Contains(path))))
            .OrderBy(f => f.Id, StringComparer.Ordinal);
    }

    public async Task<ImmutableArray<RuleDecision>> DecideAsync(CancellationToken cancellationToken = default)
    {
        var decisions = new Dictionary<string, RuleDecision>();
        var rules = new List<RuleState>();

        foreach (RuleState rule in GetUndecidedRules(_configuration))
        {
            if (RoslynatorRules.LineEndingRules.Contains(rule.Id))
            {
                decisions.Add(rule.Id, new RuleDecision(rule, RuleDecisionKind.LineEnding));
            }
            else if (_configuration.HasInvalidEntry(rule)
                // Added option would also change files where a user configured severity of the rule
                || rule.ProjectsWithoutRequiredOption.Count > 0)
            {
                decisions.Add(rule.Id, new RuleDecision(rule, RuleDecisionKind.InvalidEntry));
            }
            else
            {
                rules.Add(rule);
            }
        }

        Dictionary<string, OptionValueFindings> optionValues = await _runner.TryOptionValuesAsync(
            rules.Where(f => GetFilesWithoutOption(f).Count > 0).ToList(),
            f2 => GetFilesWithoutOption(f2),
            cancellationToken);

        // Values have to be selected first because a rule can also depend on an option of another rule.
        foreach (RuleState rule in rules)
        {
            decisions.Add(
                rule.Id,
                (optionValues.TryGetValue(rule.Id, out OptionValueFindings findings))
                    ? SelectOptionValue(rule, findings)
                    : new RuleDecision(rule, RuleDecisionKind.Enabled));
        }

        await CountFindingsAsync(decisions, cancellationToken);

        ResolveConflicts(decisions);

        return decisions.Values.OrderBy(f => f.Id, StringComparer.Ordinal).ToImmutableArray();
    }

    private static List<string> GetFilesWithoutOption(RuleState rule)
    {
        return rule.UnconfiguredFiles.Where(f => rule.FilesWithoutRequiredOption.Contains(f)).ToList();
    }

    private RuleDecision SelectOptionValue(RuleState rule, OptionValueFindings findings)
    {
        string value = null;
        var kind = RuleDecisionKind.NoOccurrence;

        if (findings.TotalCount > 0)
        {
            value = (_mode == RulesConfigureMode.All) ? findings.BestValue : findings.GetPrevailingValue();
            kind = (value is not null) ? RuleDecisionKind.Enabled : RuleDecisionKind.NoPrevailingValue;
        }

        return new RuleDecision(rule, kind)
        {
            OptionKey = findings.OptionKey,
            OptionValue = value,
            ValueCounts = findings.Counts,
        };
    }

    private async Task CountFindingsAsync(Dictionary<string, RuleDecision> decisions, CancellationToken cancellationToken)
    {
        List<RuleDecision> enabled = decisions.Values.Where(f => f.Kind == RuleDecisionKind.Enabled).ToList();

        ILookup<string, Finding> findings = await _runner.RunAsync(
            enabled.ConvertAll(f => f.Id),
            enabled.Where(f => f.OptionKey is not null).GroupBy(f => f.OptionKey).ToDictionary(f => f.Key, f => f.First().OptionValue),
            cancellationToken);

        foreach (RuleDecision decision in enabled)
        {
            RuleState rule = decision.Rule;
            List<Finding> ruleFindings = findings[decision.Id].Where(f => rule.UnconfiguredFiles.Contains(f.FilePath)).ToList();

            // Findings in files for which the value was selected are already tolerated because the value prevails.
            int limitedCount = ruleFindings.Count(f => decision.OptionKey is null || !rule.FilesWithoutRequiredOption.Contains(f.FilePath));

            decisions[decision.Id] = decision with
            {
                FindingCount = ruleFindings.Count,
                Kind = (_mode == RulesConfigureMode.Suggest && limitedCount > _maxDiagnostics)
                    ? RuleDecisionKind.HasFindings
                    : RuleDecisionKind.Enabled,
            };
        }

        foreach (string id in _runner.FailedRules)
        {
            if (decisions.TryGetValue(id, out RuleDecision decision))
                decisions[id] = new RuleDecision(decision.Rule, RuleDecisionKind.AnalyzerFailed);
        }
    }

    private void ResolveConflicts(Dictionary<string, RuleDecision> decisions)
    {
        // The opposite rule is already enabled.
        foreach (RuleDecision decision in GetEnabled())
        {
            string otherId = GetConflictingRules(decision.Id)
                .FirstOrDefault(id => _configuration.TryGetRule(id, out RuleState rule)
                    && rule.EffectiveFiles.Overlaps(decision.Rule.UnconfiguredFiles));

            if (otherId is not null)
                Reject(decision, otherId);
        }

        if (_mode == RulesConfigureMode.All)
        {
            var selectedIds = new HashSet<string>();

            foreach (RuleDecision decision in GetEnabled().OrderBy(f => f.FindingCount).ThenBy(f => f.Id, StringComparer.Ordinal))
            {
                string otherId = GetConflictingRules(decision.Id).FirstOrDefault(f => selectedIds.Contains(f));

                if (otherId is null)
                {
                    selectedIds.Add(decision.Id);
                }
                else
                {
                    Reject(decision, otherId);
                }
            }
        }
        else
        {
            // Rule with less findings takes precedence. Code does not say which rule should be enabled if the number of findings is the same.
            var selectedIds = new HashSet<string>();

            foreach (IGrouping<int, RuleDecision> grouping in GetEnabled().GroupBy(f => f.FindingCount).OrderBy(f => f.Key))
            {
                List<RuleDecision> candidates = grouping.ToList();

                RejectConflicts(candidates, selectedIds);
                candidates.RemoveAll(f => decisions[f.Id].Kind != RuleDecisionKind.Enabled);

                RejectConflicts(candidates, candidates.Select(f => f.Id).ToHashSet());
                selectedIds.UnionWith(candidates.Where(f => decisions[f.Id].Kind == RuleDecisionKind.Enabled).Select(f => f.Id));
            }
        }

        List<RuleDecision> GetEnabled() => decisions.Values.Where(f => f.Kind == RuleDecisionKind.Enabled).ToList();

        void RejectConflicts(List<RuleDecision> candidates, HashSet<string> otherIds)
        {
            foreach (RuleDecision decision in candidates)
            {
                string otherId = GetConflictingRules(decision.Id).FirstOrDefault(f => otherIds.Contains(f));

                if (otherId is not null)
                    Reject(decision, otherId);
            }
        }

        void Reject(RuleDecision decision, string otherId)
        {
            decisions[decision.Id] = decision with { Kind = RuleDecisionKind.Conflict, ConflictingRuleId = otherId };
        }
    }

    private static IEnumerable<string> GetConflictingRules(string id)
    {
        foreach ((string id1, string id2) in RoslynatorRules.Conflicts)
        {
            if (id1 == id)
            {
                yield return id2;
            }
            else if (id2 == id)
            {
                yield return id1;
            }
        }
    }

    public static ImmutableArray<ConfigFileEdit> GetEdits(IEnumerable<RuleDecision> decisions, string configFilePath, string section, string severity)
    {
        ImmutableArray<ConfigFileEdit>.Builder edits = ImmutableArray.CreateBuilder<ConfigFileEdit>();

        foreach (RuleDecision decision in decisions.Where(f => f.Kind == RuleDecisionKind.Enabled))
        {
            if (!decision.KeepsSeverity)
                edits.Add(ConfigFileEdit.AddSeverity(configFilePath, section, decision.Id, severity));

            if (decision.OptionKey is not null)
                edits.Add(ConfigFileEdit.AddEntry(configFilePath, section, decision.OptionKey, decision.OptionValue));
        }

        return edits.ToImmutable();
    }

    /// <summary>
    /// Rejects rules whose new entries would change severity or option that is already configured for a source file.
    /// </summary>
    public async Task<ImmutableArray<RuleDecision>> RejectOverridesAsync(
        ImmutableArray<RuleDecision> decisions,
        IReadOnlyList<Project> projects,
        ImmutableArray<ConfigFileEdit> edits,
        CancellationToken cancellationToken = default)
    {
        ILookup<string, string> overrides = await ProjectConfigEditor.FindOverridesAsync(projects, _configuration, edits, cancellationToken);

        return decisions
            .Select(f => (f.Kind == RuleDecisionKind.Enabled && (overrides.Contains(f.Id) || (f.OptionKey is not null && overrides.Contains(f.OptionKey))))
                ? f with { Kind = RuleDecisionKind.OverridesConfiguration }
                : f)
            .ToImmutableArray();
    }
}
