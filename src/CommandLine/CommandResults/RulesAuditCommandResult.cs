// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using Roslynator.CommandLine.Rules;

namespace Roslynator.CommandLine;

internal class RulesAuditCommandResult : CommandResult
{
    public RulesAuditCommandResult(CommandStatus status, ImmutableArray<RuleIssue> issues)
        : base(status)
    {
        Issues = issues;
    }

    public ImmutableArray<RuleIssue> Issues { get; }
}
