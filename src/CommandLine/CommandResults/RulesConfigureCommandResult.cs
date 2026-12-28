// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using Roslynator.CommandLine.Rules;

namespace Roslynator.CommandLine;

internal class RulesConfigureCommandResult : CommandResult
{
    public RulesConfigureCommandResult(CommandStatus status, ImmutableArray<RuleDecision> decisions)
        : base(status)
    {
        Decisions = decisions;
    }

    public ImmutableArray<RuleDecision> Decisions { get; }
}
