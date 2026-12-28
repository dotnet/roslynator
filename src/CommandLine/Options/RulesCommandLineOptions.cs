// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using CommandLine;

namespace Roslynator.CommandLine;

public abstract class RulesCommandLineOptions : MSBuildCommandLineOptions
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
        longName: "ignore-analyzer-references",
        HelpText = "Indicates whether analyzers that are referenced in a project should be ignored.")]
    public bool IgnoreAnalyzerReferences { get; set; }
}
