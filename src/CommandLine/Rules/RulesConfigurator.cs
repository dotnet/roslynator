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

    public RulesConfigurator(RulesConfiguration configuration, RuleTrialRunner runner, RulesConfigureMode mode)
    {
        _configuration = configuration;
        _runner = runner;
        _mode = mode;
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
            int count = findings[decision.Id].Count(f => decision.Rule.UnconfiguredFiles.Contains(f.FilePath));

            decisions[decision.Id] = decision with
            {
                FindingCount = count,
                Kind = (_mode == RulesConfigureMode.Suggest && decision.OptionKey is null && count > 0)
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
            // Code complies with both rules so it does not say which one should be enabled.
            ImmutableHashSet<string> enabledIds = GetEnabled().Select(f => f.Id).ToImmutableHashSet();

            foreach (RuleDecision decision in GetEnabled())
            {
                string otherId = GetConflictingRules(decision.Id).FirstOrDefault(f => enabledIds.Contains(f));

                if (otherId is not null)
                    Reject(decision, otherId);
            }
        }

        List<RuleDecision> GetEnabled() => decisions.Values.Where(f => f.Kind == RuleDecisionKind.Enabled).ToList();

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
            edits.Add(ConfigFileEdit.AddSeverity(configFilePath, section, decision.Id, severity));

            if (decision.OptionKey is not null)
                edits.Add(ConfigFileEdit.AddEntry(configFilePath, section, decision.OptionKey, decision.OptionValue));
        }

        return edits.ToImmutable();
    }

    /// <summary>
    /// Rejects rules whose new entries would change severity or option that is already configured for a source file.
    /// It can happen if the existing entry is in .globalconfig or in a section that precedes the changed one.
    /// </summary>
    public async Task<ImmutableArray<RuleDecision>> RejectOverridesAsync(
        ImmutableArray<RuleDecision> decisions,
        IReadOnlyList<Project> projects,
        ImmutableArray<ConfigFileEdit> edits,
        CancellationToken cancellationToken = default)
    {
        List<RuleDecision> enabled = decisions.Where(f => f.Kind == RuleDecisionKind.Enabled).ToList();
        var rejectedIds = new HashSet<string>();
        int i = 0;

        foreach (Project newProject in ProjectConfigEditor.ApplyEdits(projects, _configuration, edits))
        {
            Project project = projects[i++];

            foreach (Document document in project.Documents.Where(f => f.FilePath is not null && _configuration.IsSourceFile(f.FilePath)))
            {
                SyntaxTree tree = await document.GetSyntaxTreeAsync(cancellationToken);
                SyntaxTree newTree = await newProject.GetDocument(document.Id).GetSyntaxTreeAsync(cancellationToken);
                AnalyzerConfigOptions options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
                AnalyzerConfigOptions newOptions = newProject.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(newTree);

                foreach (RuleDecision decision in enabled)
                {
                    DiagnosticDescriptor descriptor = decision.Rule.Descriptor;

                    bool isSeverityChanged = RulesConfiguration.IsConfigured(decision.Id, tree, project.CompilationOptions, cancellationToken)
                        && descriptor.GetEffectiveSeverity(tree, project.CompilationOptions, cancellationToken)
                            != descriptor.GetEffectiveSeverity(newTree, newProject.CompilationOptions, cancellationToken);

                    bool isOptionChanged = decision.OptionKey is not null
                        && options.TryGetValue(decision.OptionKey, out string value)
                        && newOptions.TryGetValue(decision.OptionKey, out string newValue)
                        && !string.Equals(value, newValue, StringComparison.OrdinalIgnoreCase);

                    if (isSeverityChanged
                        || isOptionChanged)
                    {
                        rejectedIds.Add(decision.Id);
                    }
                }
            }
        }

        return decisions
            .Select(f => (rejectedIds.Contains(f.Id)) ? f with { Kind = RuleDecisionKind.OverridesConfiguration } : f)
            .ToImmutableArray();
    }
}
