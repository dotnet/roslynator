// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Describes whether a rule should be enabled and why.
/// </summary>
internal sealed record RuleDecision(RuleState Rule, RuleDecisionKind Kind)
{
    public string Id => Rule.Id;

    /// <summary>
    /// Number of findings with the resulting configuration.
    /// </summary>
    public int FindingCount { get; init; }

    /// <summary>
    /// Option that has to be set together with the rule, or <c>null</c> if no option is necessary or if it is already set.
    /// </summary>
    public string OptionKey { get; init; }

    public string OptionValue { get; init; }

    /// <summary>
    /// The rule is enabled by default and its severity is set by <c>dotnet_analyzer_diagnostic</c>, so it is sufficient to add the option.
    /// </summary>
    public bool KeepsSeverity => OptionKey is not null && Rule.Descriptor.IsEnabledByDefault && Rule.HasBulkSeverity;

    /// <summary>
    /// Number of findings for each value of the option.
    /// </summary>
    public ImmutableArray<(string Value, int Count)> ValueCounts { get; init; } = [];

    /// <summary>
    /// Id of a rule that requires the opposite.
    /// </summary>
    public string ConflictingRuleId { get; init; }
}
