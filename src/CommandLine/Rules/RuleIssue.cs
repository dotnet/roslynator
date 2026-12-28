// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;

namespace Roslynator.CommandLine.Rules;

internal sealed record RuleIssue(
    RuleIssueKind Kind,
    string RuleId,
    string Message,
    string FilePath = null,
    int? LineIndex = null)
{
    /// <summary>
    /// Id of the other rule if the issue is a conflict of two rules.
    /// </summary>
    public string ConflictingRuleId { get; init; }

    /// <summary>
    /// Edits that fix the issue. It is empty if the issue cannot be fixed without analyzing source code.
    /// </summary>
    public ImmutableArray<ConfigFileEdit> Edits { get; init; } = [];

    /// <summary>
    /// Reason why the issue cannot be fixed automatically even though it is known how to fix it.
    /// </summary>
    public string Restriction { get; init; }

    /// <summary>
    /// Indicates that a severity or a required option of a rule has not been decided. It is not a problem in the existing configuration.
    /// </summary>
    public bool IsUndecided => Kind is RuleIssueKind.UndecidedOption or RuleIssueKind.PartiallyConfiguredRule or RuleIssueKind.UndecidedRule;
}
