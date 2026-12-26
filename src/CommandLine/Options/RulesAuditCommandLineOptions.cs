// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using CommandLine;

namespace Roslynator.CommandLine;

[Verb(CommandGroups.Rules + " audit", HelpText = "Finds problems in the configuration of Roslynator analyzers.")]
public sealed class RulesAuditCommandLineOptions : MSBuildCommandLineOptions
{
    [Value(
        index: 0,
        HelpText = "Path to one or more project/solution files.",
        MetaName = "<PROJECT|SOLUTION>")]
    public IEnumerable<string> Paths { get; set; }

    [Option(
        shortName: OptionShortNames.AnalyzerAssemblies,
        longName: "analyzer-assemblies",
        HelpText = "Define one or more paths to an analyzer assembly or a directory that should be searched recursively for analyzer assemblies.",
        MetaValue = "<PATH>")]
    public IEnumerable<string> AnalyzerAssemblies { get; set; }

    [Option(
        longName: "fail-on-issues",
        HelpText = "Return non-zero exit code if there are issues that are not fixed. Rules without configured severity are not considered as issues.")]
    public bool FailOnIssues { get; set; }

    [Option(
        longName: "fix",
        HelpText = "Fix issues that can be fixed without analyzing source code.")]
    public bool Fix { get; set; }

    [Option(
        longName: "ignore-analyzer-references",
        HelpText = "Indicates whether analyzers that are referenced in a project should be ignored.")]
    public bool IgnoreAnalyzerReferences { get; set; }
}
