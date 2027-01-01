// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using CommandLine;
using Roslynator.CommandLine.Rules;

namespace Roslynator.CommandLine;

[Verb(CommandGroups.Rules + " configure", HelpText = "Tries Roslynator analyzers that are not configured on existing code and enables those that the code complies with.")]
public sealed class RulesConfigureCommandLineOptions : RulesCommandLineOptions
{
    [Option(
        longName: OptionNames.ConfigFile,
        HelpText = "Path to existing .editorconfig that should be changed. The option is required if there are more .editorconfig files that apply to all source files.",
        MetaValue = "<FILE_PATH>")]
    public string ConfigFile { get; set; }

    [Option(
        shortName: OptionShortNames.DryRun,
        longName: "dry-run",
        HelpText = "Show which rules would be enabled but do not change any file.")]
    public bool DryRun { get; set; }

    // Nullable so explicitly specified value can be distinguished from the default one.
    [Option(
        longName: OptionNames.MaxDiagnostics,
        HelpText = "Maximum number of diagnostics that a rule can report in existing code to be enabled. Default is 0. The limit applies to each rule separately. It does not apply to files for which the command selects a value of a required option.",
        MetaValue = "<NUM>")]
    public int? MaxDiagnostics { get; set; }

    [Option(
        longName: OptionNames.Mode,
        HelpText = "Defines which rules should be enabled. Allowed values are suggest (default) and all. Mode suggest enables rules that do not exceed --max-diagnostics. If a required option is not set, the value that at least 90 % of places in existing code comply with is used. Mode all enables rules regardless of the number of diagnostics.",
        MetaValue = "<MODE>")]
    public string Mode { get; set; }

    [Option(
        longName: OptionNames.Severity,
        HelpText = "Defines severity of enabled rules. Allowed values are suggestion (default), warning and error.",
        MetaValue = "<SEVERITY>")]
    public string Severity { get; set; }

    internal bool TryGetMaxDiagnostics(RulesConfigureMode mode, out int maxDiagnostics)
    {
        maxDiagnostics = MaxDiagnostics ?? 0;

        if (maxDiagnostics < 0)
        {
            Logger.WriteLine($"Value of option '--{OptionNames.MaxDiagnostics}' must be equal or greater than 0.", Roslynator.Verbosity.Quiet);
            return false;
        }

        if (MaxDiagnostics is not null
            && mode == RulesConfigureMode.All)
        {
            Logger.WriteLine($"Option '--{OptionNames.MaxDiagnostics}' cannot be used with '--{OptionNames.Mode} all' because the mode enables rules regardless of the number of diagnostics.", Roslynator.Verbosity.Quiet);
            return false;
        }

        return true;
    }
}
