// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Linq;
using CommandLine;

namespace Roslynator.CommandLine;

[Verb(CommandGroups.Symbol + " remove", HelpText = "Removes declarations of symbols in the specified project or solution.")]
public class RemoveSymbolCommandLineOptions : AbstractFindSymbolCommandLineOptions
{
    [Option(
        shortName: OptionShortNames.DryRun,
        longName: "dry-run",
        HelpText = "List symbols to be removed but do not save changes to a disk.")]
    public bool DryRun { get; set; }

    /// <summary>
    /// Without a filter the command would remove all symbols, including those that are used.
    /// </summary>
    internal void EnsureFilterIsSpecified()
    {
        if (!Unused
            && SymbolKind?.Any() != true
            && Visibility?.Any() != true
            && WithAttribute?.Any() != true
            && WithoutAttribute?.Any() != true
            && Match is null
            && MatchFrom is null)
        {
            throw new UserErrorException("At least one of these options is required to select symbols to be removed: "
                + $"'--{OptionNames.Unused}', '--{OptionNames.SymbolKind}', '--{OptionNames.Visibility}', "
                + $"'--{OptionNames.WithAttribute}', '--{OptionNames.WithoutAttribute}', "
                + $"'--{OptionNames.Match}', '--{OptionNames.MatchFrom}'.");
        }
    }
}
