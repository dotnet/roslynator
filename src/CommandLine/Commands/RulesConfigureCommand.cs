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

        List<RuleDecision> enabled = decisions.Where(f => f.Kind == RuleDecisionKind.Enabled).ToList();

        bool isUpdated = !Options.DryRun && edits.Any();

        if (isUpdated)
            ConfigFile.Update(configFilePath, edits, configuration.FindConfigFile(configFilePath));

        WriteEnabledRules(enabled, configuration, configFilePath, isUpdated);
        WriteOtherRules(decisions, configuration);
        WriteUnknownRules(configuration.UnknownRules);

        if (enabled.Count > 0)
        {
            WriteBuildWarning(enabled, projects);

            if (configFilePath is null)
            {
                WriteLine(Verbosity.Quiet);
                WriteLine("There is no .editorconfig in the repository that is applied to all source files. Use option '--config-file' to specify a file, it will be created if it does not exist.", Colors.Message_Warning, Verbosity.Quiet);

                if (!Options.DryRun)
                    return new RulesConfigureCommandResult(CommandStatus.Fail, decisions);
            }
            else
            {
                WriteOtherProjects(configFilePath, configuration);
            }
        }

        return new RulesConfigureCommandResult(CommandStatus.Success, decisions);
    }

    private bool TryGetConfigFile(RulesConfiguration configuration, out string path)
    {
        if (Options.ConfigFile is null)
        {
            path = configuration.FindCommonConfigFile() ?? configuration.GetNewConfigFilePath();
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

    private static void WriteEnabledRules(List<RuleDecision> decisions, RulesConfiguration configuration, string configFilePath, bool isUpdated)
    {
        WriteLine(Verbosity.Minimal);

        if (decisions.Count == 0)
        {
            WriteLine("There are no rules to enable", ConsoleColors.Green, Verbosity.Minimal);
            return;
        }

        string text = $"{FormatCount(decisions.Count, "rule", "rules")} {((isUpdated) ? "enabled" : "would be enabled")}";

        if (configFilePath is not null)
        {
            text += $" in '{configuration.GetDisplayPath(configFilePath)}'";

            if (configuration.FindConfigFile(configFilePath) is null)
                text += " (new file)";
        }

        WriteLine(text + ":", ConsoleColors.Green, Verbosity.Minimal);

        foreach (RuleDecision decision in decisions)
        {
            WriteLine($"  {decision.Id} {configuration.GetTitle(decision.Id)}{GetDetails(decision)}", Verbosity.Normal);

            if (decision.OptionKey is not null)
                WriteLine($"    {decision.OptionKey} = {decision.OptionValue}", Verbosity.Normal);

            if (decision.KeepsSeverity)
                WriteLine("    Only the option is added, severity is set by dotnet_analyzer_diagnostic", Verbosity.Detailed);

            string files = configuration.GetConfiguredFiles(decision.Id);

            if (files is not null)
                WriteLine($"    Existing configuration stays in effect in {files}", Verbosity.Detailed);
        }
    }

    private static void WriteOtherRules(ImmutableArray<RuleDecision> decisions, RulesConfiguration configuration)
    {
        List<RuleDecision> others = decisions.Where(f => f.Kind != RuleDecisionKind.Enabled).ToList();

        if (others.Count == 0)
            return;

        string text = $"{FormatCount(others.Count, "rule was", "rules were")} not enabled";

        if (!ShouldWrite(Verbosity.Detailed))
            text += " (use '--verbosity detailed' to see why)";

        WriteLine(Verbosity.Normal);
        WriteLine(text, Verbosity.Normal);

        foreach (IGrouping<RuleDecisionKind, RuleDecision> grouping in others.GroupBy(f => f.Kind).OrderBy(f => f.Key))
        {
            WriteLine(Verbosity.Detailed);
            WriteLine($"{GetReason(grouping.Key)} ({grouping.Count()}):", ConsoleColors.Yellow, Verbosity.Detailed);

            foreach (RuleDecision decision in grouping)
                WriteLine($"  {decision.Id} {configuration.GetTitle(decision.Id)}{GetDetails(decision)}", Verbosity.Detailed);
        }

        WriteLine(Verbosity.Detailed);
        WriteLine("Set severity of a rule to 'none' if you do not want to use it. The rule will not be offered again.", Verbosity.Detailed);
    }

    private static string GetReason(RuleDecisionKind kind)
    {
        return kind switch
        {
            RuleDecisionKind.HasFindings => "Existing code does not comply with the rule",
            RuleDecisionKind.NoPrevailingValue => "Existing code does not follow one style",
            RuleDecisionKind.NoOccurrence => "There is no code that would show which style to use",
            RuleDecisionKind.Conflict => "Another rule requires the opposite",
            RuleDecisionKind.LineEnding => "Line endings can be changed by Git so choose the rule manually",
            RuleDecisionKind.OverridesConfiguration => "It would change severity (including dotnet_analyzer_diagnostic) or option that is already configured for some files",
            RuleDecisionKind.InvalidEntry => "Severity or option of the rule has invalid value, run 'roslynator rules audit' to find it",
            RuleDecisionKind.AnalyzerFailed => "The analyzer failed",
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

    private void WriteBuildWarning(List<RuleDecision> decisions, IEnumerable<Project> projects)
    {
        int keptCount = decisions.Where(f => f.KeepsSeverity).Sum(f => f.FindingCount);

        if (keptCount > 0)
        {
            WriteLine(Verbosity.Minimal);
            WriteLine($"Enabled rules whose severity is set by dotnet_analyzer_diagnostic report {FormatCount(keptCount, "place", "places")} in existing code. Build can fail if the severity is warning or error.", Colors.Message_Warning, Verbosity.Minimal);
        }

        int count = decisions.Where(f => !f.KeepsSeverity).Sum(f => f.FindingCount);

        if (count == 0
            || Severity == RuleSeverity.Suggestion)
        {
            return;
        }

        string text = $"Enabled rules report {FormatCount(count, Severity.ToString().ToLowerInvariant(), Severity.ToString().ToLowerInvariant() + "s")} in existing code. ";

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
