// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rules;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

internal class RulesConfigureCommand : RulesCommand<RulesConfigureCommandResult>
{
    public RulesConfigureCommand(
        RulesConfigureCommandLineOptions options,
        RulesConfigureMode mode,
        RuleSeverity severity,
        in ProjectFilter projectFilter,
        FileSystemFilter fileSystemFilter)
        : base(options, projectFilter, fileSystemFilter)
    {
        Options = options;
        Mode = mode;
        Severity = severity;
    }

    public RulesConfigureCommandLineOptions Options { get; }

    public RulesConfigureMode Mode { get; }

    public RuleSeverity Severity { get; }

    public override async Task<RulesConfigureCommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        WriteLine($"Configure rules in '{GetFilePath(projectOrSolution)}'", ConsoleColors.Cyan, Verbosity.Minimal);

        List<Project> projects = GetProjects(projectOrSolution).Where(f => f.Language == LanguageNames.CSharp).ToList();
        RulesConfiguration configuration = await LoadConfigurationAsync(projectOrSolution, projects, cancellationToken);

        if (configuration.Rules.Count == 0)
        {
            WriteNoAnalyzers();
            return new RulesConfigureCommandResult(CommandStatus.Fail, []);
        }

        if (configuration.SourceFiles.Count == 0)
        {
            WriteLine("No C# source files found.", Colors.Message_Warning, Verbosity.Quiet);
            return new RulesConfigureCommandResult(CommandStatus.Fail, []);
        }

        if (!TryGetConfigFile(configuration, out string configFilePath))
            return new RulesConfigureCommandResult(CommandStatus.Fail, []);

        int ruleCount = RulesConfigurator.GetUndecidedRules(configuration).Count();

        if (ruleCount == 0)
        {
            WriteUnknownRules(configuration.UnknownRules);
            WriteLine(Verbosity.Minimal);
            WriteLine("There is nothing to do, all rules are already configured", ConsoleColors.Green, Verbosity.Minimal);
            return new RulesConfigureCommandResult(CommandStatus.Success, []);
        }

        if (configFilePath is not null
            && !VerifyNoOtherUsages(configFilePath, configuration)
            && !Options.DryRun)
        {
            return new RulesConfigureCommandResult(CommandStatus.Fail, []);
        }

        WriteLine($"Analyze code to decide about {FormatCount(ruleCount, "rule", "rules")} without configuration...", Verbosity.Minimal);

        await WriteCompilationErrorsAsync(projects, cancellationToken);

        var runner = new RuleTrialRunner(projects, configuration, f2 => CreateAnalyzerLoader(f2));
        var configurator = new RulesConfigurator(configuration, runner, Mode);

        ImmutableArray<RuleDecision> decisions = await configurator.DecideAsync(cancellationToken);
        ImmutableArray<ConfigFileEdit> edits = ImmutableArray<ConfigFileEdit>.Empty;

        if (configFilePath is not null)
        {
            string section = configuration.GetCommonSection(configFilePath);
            string severity = Severity.ToString().ToLowerInvariant();

            decisions = await configurator.RejectOverridesAsync(
                decisions,
                projects,
                RulesConfigurator.GetEdits(decisions, configFilePath, section, severity),
                cancellationToken);

            edits = RulesConfigurator.GetEdits(decisions, configFilePath, section, severity);
        }

        WriteDecisions(decisions, configuration);
        WriteUnknownRules(configuration.UnknownRules);

        int enabledCount = decisions.Count(f => f.Kind == RuleDecisionKind.Enabled);

        if (enabledCount > 0)
        {
            WriteBuildWarning(decisions, projects);
        }

        WriteLine(Verbosity.Minimal);

        if (configFilePath is null
            && enabledCount > 0)
        {
            WriteLine("There is no .editorconfig in the repository that is applied to all source files. Use option '--config-file' to specify a file, it will be created if it does not exist.", Colors.Message_Warning, Verbosity.Quiet);

            if (!Options.DryRun)
                return new RulesConfigureCommandResult(CommandStatus.Fail, decisions);
        }

        string summary = $"{FormatCount(enabledCount, "rule", "rules")} {((Options.DryRun) ? "would be enabled" : "enabled")}, {decisions.Length - enabledCount} left without configuration";

        if (Options.DryRun)
        {
            summary += " (dry run, no file was changed)";
        }
        else if (edits.Any())
        {
            ConfigFile.Update(configFilePath, edits, configuration.FindConfigFile(configFilePath));
            summary += $", updated '{configuration.GetDisplayPath(configFilePath)}'";
        }

        WriteLine(summary, ConsoleColors.Green, Verbosity.Minimal);

        if (enabledCount < decisions.Length)
            WriteLine("Set severity of a rule to 'none' if you do not want to use it. The rule will not be offered again.", Verbosity.Normal);

        return new RulesConfigureCommandResult(CommandStatus.Success, decisions);
    }

    // Rules must not be enabled in code that was not analyzed.
    private bool VerifyNoOtherUsages(string configFilePath, RulesConfiguration configuration)
    {
        ImmutableArray<string> projects = configuration.GetOtherProjects(configFilePath);
        string displayPath = configuration.GetDisplayPath(configFilePath);
        var advices = new List<string>();

        if (projects.Any())
        {
            WriteLine(Verbosity.Quiet);
            WriteLine($"File '{displayPath}' is also used by projects that are not analyzed:", Colors.Message_Warning, Verbosity.Quiet);

            foreach (string path in projects)
                WriteLine($"  {configuration.GetDisplayPath(path)}{((configuration.IsIncompleteProject(path)) ? " (not loaded or not restored)" : "")}", Verbosity.Quiet);

            if (projects.Any(f => configuration.IsIncompleteProject(f)))
                advices.Add("Run 'dotnet restore' and check that all projects can be loaded.");

            if (projects.Any(f => !configuration.IsIncompleteProject(f)))
                advices.Add($"Run the command on a solution that contains all these projects or use option '--{OptionNames.ConfigFile}' to specify .editorconfig that is used only by analyzed projects.");
        }

        if (configuration.HasExcludedSourceFiles(configFilePath))
        {
            WriteLine(Verbosity.Quiet);
            WriteLine($"File '{displayPath}' is also used by source files that are excluded from the analysis.", Colors.Message_Warning, Verbosity.Quiet);

            advices.Add($"Do not exclude source files or use option '--{OptionNames.ConfigFile}' to specify .editorconfig that is used only by analyzed source files.");
        }

        if (advices.Count == 0)
            return true;

        WriteLine(Verbosity.Quiet);

        if (!Options.DryRun)
            WriteLine("No file was changed because rules would be enabled also in code that was not analyzed.", Colors.Message_Warning, Verbosity.Quiet);

        foreach (string advice in advices)
            WriteLine(advice, Verbosity.Quiet);

        WriteLine(Verbosity.Quiet);

        return false;
    }

    private bool TryGetConfigFile(RulesConfiguration configuration, out string path)
    {
        if (Options.ConfigFile is null)
        {
            path = configuration.FindCommonConfigFile();
            return true;
        }

        path = Path.GetFullPath(Options.ConfigFile);

        if (Path.GetFileName(path) != ".editorconfig")
        {
            WriteLine($"Name of the config file has to be '.editorconfig': '{path}'", Colors.Message_Warning, Verbosity.Quiet);
            return false;
        }

        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            WriteLine($"Directory of the config file does not exist: '{path}'", Colors.Message_Warning, Verbosity.Quiet);
            return false;
        }

        if (!configuration.IsCommonConfigFile(path))
        {
            WriteLine($"Config file '{path}' is not applied to all source files. Use a file in a parent directory or limit analyzed files with '--{OptionNames.Projects}' or '--include'.", Colors.Message_Warning, Verbosity.Quiet);
            return false;
        }

        ConfigFile file = configuration.FindConfigFile(path);

        if (file is not null)
        {
            // Path specified by a user can differ in casing.
            path = file.Path;
        }
        else if (File.Exists(path))
        {
            WriteLine($"Config file '{path}' is not used by analyzed projects.", Colors.Message_Warning, Verbosity.Quiet);
            return false;
        }

        return true;
    }

    private static async Task WriteCompilationErrorsAsync(IEnumerable<Project> projects, CancellationToken cancellationToken)
    {
        var names = new List<string>();

        foreach (Project project in projects)
        {
            Compilation compilation = await project.GetCompilationAsync(cancellationToken);

            // Warnings can be reported as errors.
            if (compilation.GetDiagnostics(cancellationToken).Any(f => f.DefaultSeverity == DiagnosticSeverity.Error))
                names.Add(project.Name);
        }

        if (names.Count > 0)
            WriteLine($"Results can be inaccurate because these projects have compilation errors: {string.Join(", ", names)}", Colors.Message_Warning, Verbosity.Minimal);
    }

    private static void WriteDecisions(ImmutableArray<RuleDecision> decisions, RulesConfiguration configuration)
    {
        foreach (IGrouping<RuleDecisionKind, RuleDecision> grouping in decisions.GroupBy(f => f.Kind).OrderBy(f => f.Key))
        {
            WriteLine(Verbosity.Normal);
            WriteLine($"{GetHeading(grouping.Key)} ({grouping.Count()}):", ConsoleColors.Yellow, Verbosity.Normal);

            foreach (RuleDecision decision in grouping)
            {
                WriteLine($"  {decision.Id} {configuration.GetTitle(decision.Id)}{GetDetails(decision)}", Verbosity.Normal);

                if (decision.Kind == RuleDecisionKind.Enabled)
                {
                    if (decision.OptionKey is not null)
                        WriteLine($"    {decision.OptionKey} = {decision.OptionValue}", Verbosity.Normal);

                    if (decision.KeepsSeverity)
                        WriteLine("    Only the option is added, severity is set by dotnet_analyzer_diagnostic", Verbosity.Normal);

                    string files = configuration.GetConfiguredFiles(decision.Id);

                    if (files is not null)
                        WriteLine($"    Existing configuration stays in effect in {files}", Verbosity.Normal);
                }
            }
        }
    }

    private static string GetHeading(RuleDecisionKind kind)
    {
        return kind switch
        {
            RuleDecisionKind.Enabled => "Rules to enable",
            RuleDecisionKind.HasFindings => "Not enabled, existing code does not comply with the rule",
            RuleDecisionKind.NoPrevailingValue => "Not enabled, existing code does not follow one style",
            RuleDecisionKind.NoOccurrence => "Not enabled, there is no code that would show which style to use",
            RuleDecisionKind.Conflict => "Not enabled, another rule requires the opposite",
            RuleDecisionKind.LineEnding => "Not enabled, line endings can be changed by Git so choose the rule manually",
            RuleDecisionKind.OverridesConfiguration => "Not enabled, it would change severity (including dotnet_analyzer_diagnostic) or option that is already configured for some files",
            RuleDecisionKind.InvalidEntry => "Not enabled, severity or option of the rule has invalid value, run 'roslynator rules audit' to find it",
            RuleDecisionKind.AnalyzerFailed => "Not enabled, the analyzer failed",
            _ => throw new InvalidOperationException($"Unknown enum value '{kind}'."),
        };
    }

    private static string GetDetails(RuleDecision decision)
    {
        return decision.Kind switch
        {
            RuleDecisionKind.Enabled => (decision.FindingCount > 0) ? $" ({GetPlaces(decision.FindingCount)} to change)" : "",
            RuleDecisionKind.HasFindings => $" ({GetPlaces(decision.FindingCount)} to change)",
            RuleDecisionKind.NoPrevailingValue => $" (places to change: {string.Join(", ", decision.ValueCounts.Select(f => $"{f.Value} {f.Count}"))})",
            RuleDecisionKind.Conflict => $" (contradicts {decision.ConflictingRuleId})",
            _ => "",
        };
    }

    private static string GetPlaces(int count) => FormatCount(count, "place", "places");

    private void WriteBuildWarning(ImmutableArray<RuleDecision> decisions, IEnumerable<Project> projects)
    {
        int keptCount = decisions.Where(f => f.Kind == RuleDecisionKind.Enabled && f.KeepsSeverity).Sum(f => f.FindingCount);

        if (keptCount > 0)
        {
            WriteLine(Verbosity.Minimal);
            WriteLine($"The rules whose severity is set by dotnet_analyzer_diagnostic report {FormatCount(keptCount, "place", "places")} in existing code. Build can fail if the severity is warning or error.", Colors.Message_Warning, Verbosity.Minimal);
        }

        int count = decisions.Where(f => f.Kind == RuleDecisionKind.Enabled && !f.KeepsSeverity).Sum(f => f.FindingCount);

        if (count == 0
            || Severity == RuleSeverity.Suggestion)
        {
            return;
        }

        string text = $"The rules to enable report {FormatCount(count, Severity.ToString().ToLowerInvariant(), Severity.ToString().ToLowerInvariant() + "s")} in existing code. ";

        if (Severity == RuleSeverity.Error)
        {
            text += "Build will fail until they are fixed.";
        }
        else if (projects.Any(f => f.CompilationOptions.GeneralDiagnosticOption == ReportDiagnostic.Error))
        {
            text += "Build will fail until they are fixed because warnings are treated as errors (TreatWarningsAsErrors).";
        }
        else
        {
            text += "Build will fail if warnings are treated as errors, for example in CI.";
        }

        WriteLine(Verbosity.Minimal);
        WriteLine(text, Colors.Message_Warning, Verbosity.Minimal);
    }
}
