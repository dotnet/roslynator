// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;

namespace Roslynator.CommandLine.Rules;

internal sealed record RuleMetadata(
    string Id,
    bool IsRemoved,
    string ObsoleteMessage,
    ImmutableArray<RuleOption> Options);
