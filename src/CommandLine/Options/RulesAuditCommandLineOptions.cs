// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using CommandLine;

namespace Roslynator.CommandLine;

[Verb(CommandGroups.Rules + " audit", HelpText = "Finds problems in the configuration of Roslynator analyzers.")]
public sealed class RulesAuditCommandLineOptions : RulesCommandLineOptions
{
    [Option(
        longName: "fail-on-issues",
        HelpText = "Return non-zero exit code if there are issues that are not fixed. Rules without configured severity are not considered as issues.")]
    public bool FailOnIssues { get; set; }

    [Option(
        longName: "fix",
        HelpText = "Fix issues. Source code is analyzed only if a required option is missing or if rules contradict each other.")]
    public bool Fix { get; set; }
}
