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
    /// Edits that fix the issue. It is empty if the issue cannot be fixed without analyzing source code.
    /// </summary>
    public ImmutableArray<ConfigFileEdit> Edits { get; init; } = [];

    /// <summary>
    /// Indicates that a severity of a rule has not been decided. It is not a problem in the existing configuration.
    /// </summary>
    public bool IsUndecided => Kind is RuleIssueKind.PartiallyConfiguredRule or RuleIssueKind.UndecidedRule;
}

internal enum RuleIssueKind
{
    RemovedRule,
    DuplicateKey,
    EntryOutsideSection,
    InvalidOptionValue,
    IneffectiveOption,
    MissingRequiredOption,
    ConflictingRules,
    PartiallyConfiguredRule,
    UndecidedRule,
}
