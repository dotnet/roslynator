// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Contains projects and source files where two contradictory rules are enabled.
/// </summary>
internal sealed class RuleConflict
{
    public HashSet<string> Projects { get; } = [];

    public HashSet<string> Files { get; } = [];
}
