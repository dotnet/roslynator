// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Compares values of an option by the number of places that do not comply with them.
/// </summary>
internal sealed class OptionValueFindings
{
    /// <summary>
    /// Share of places that have to comply with a value so the value is considered as a style of the code.
    /// </summary>
    public const double PrevailingShare = 0.9;

    public OptionValueFindings(string optionKey, IEnumerable<(string Value, IReadOnlyCollection<Finding> Findings)> values)
    {
        OptionKey = optionKey;
        Counts = values.Select(f => (f.Value, f.Findings.Count)).ToImmutableArray();
        TotalCount = values.SelectMany(f => f.Findings).Distinct().Count();
    }

    public string OptionKey { get; }

    /// <summary>
    /// Number of findings for each value.
    /// </summary>
    public ImmutableArray<(string Value, int Count)> Counts { get; }

    /// <summary>
    /// Number of places where at least one value is not complied with.
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Value with the lowest number of findings.
    /// </summary>
    public string BestValue => Counts.OrderBy(f => f.Count).First().Value;

    /// <summary>
    /// Gets the value that clearly prevails in the code, or <c>null</c> if there is no such value.
    /// </summary>
    public string GetPrevailingValue()
    {
        int minCount = Counts.Min(f => f.Count);

        return (Counts.Count(f => f.Count == minCount) == 1
            && IsPrevailing(minCount, TotalCount))
            ? BestValue
            : null;
    }

    public static bool IsPrevailing(int findingCount, int totalCount)
    {
        return totalCount > 0
            && totalCount - findingCount >= Math.Ceiling(totalCount * PrevailingShare);
    }
}
