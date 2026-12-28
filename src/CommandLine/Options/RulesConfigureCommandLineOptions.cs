// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using CommandLine;

namespace Roslynator.CommandLine;

[Verb(CommandGroups.Rules + " configure", HelpText = "Enables Roslynator analyzers that are disabled by default according to existing code.")]
public sealed class RulesConfigureCommandLineOptions : RulesCommandLineOptions
{
    [Option(
        longName: OptionNames.ConfigFile,
        HelpText = "Path to .editorconfig that should be changed. It is created if it does not exist. Default is the topmost .editorconfig in the repository that is applied to all source files. If there is no .editorconfig, it is created in the root directory of the repository.",
        MetaValue = "<FILE_PATH>")]
    public string ConfigFile { get; set; }

    [Option(
        shortName: OptionShortNames.DryRun,
        longName: "dry-run",
        HelpText = "Show which rules would be enabled but do not change any file.")]
    public bool DryRun { get; set; }

    [Option(
        longName: OptionNames.Mode,
        HelpText = "Defines which rules should be enabled. Allowed values are suggest (default) to enable rules that existing code complies with and all to enable all rules.",
        MetaValue = "<MODE>")]
    public string Mode { get; set; }

    [Option(
        longName: OptionNames.Severity,
        HelpText = "Defines severity of enabled rules. Allowed values are suggestion (default), warning and error.",
        MetaValue = "<SEVERITY>")]
    public string Severity { get; set; }
}
