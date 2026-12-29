// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using CommandLine;

namespace Roslynator.CommandLine;

[CommandAlias("find-symbol")]
[Verb(CommandGroups.Symbol + " find", HelpText = "Finds symbols in the specified project or solution.")]
public class FindSymbolCommandLineOptions : AbstractFindSymbolCommandLineOptions
{
    // Superseded by command 'symbol remove'.
    [Hidden]
    [Option(
        longName: "remove",
        HelpText = "Remove found symbols' declarations.")]
    public bool Remove { get; set; }
}
