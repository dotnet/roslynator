// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.Linq;

namespace Roslynator.CommandLine.Rules;

internal sealed record RuleMetadata(
    string Id,
    bool IsRemoved,
    string ObsoleteMessage,
    ImmutableArray<RuleOption> Options);

internal readonly record struct RuleOption(string Key, bool IsRequired);

/// <param name="Key">Key of the option, including prefix 'roslynator_'.</param>
/// <param name="Values">Allowed values, or empty array if any number is allowed.</param>
internal sealed record OptionMetadata(string Key, ImmutableArray<string> Values)
{
    public string DisplayValues => (Values.IsEmpty) ? "<NUM>" : string.Join("|", Values);

    public bool IsValid(string value)
    {
        return (Values.IsEmpty)
            ? int.TryParse(value, out _)
            : Values.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
}
