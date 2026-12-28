// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Roslynator.Diagnostics;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Runs rules with a configuration that exists only in memory and collects their findings.
/// </summary>
internal sealed class RuleTrialRunner
{
    private const string ConfigFileName = "roslynator_trial.globalconfig";

    private readonly ImmutableArray<Project> _projects;
    private readonly RulesConfiguration _configuration;
    private readonly Func<IEnumerable<string>, AnalyzerLoader> _createAnalyzerLoader;
    private readonly HashSet<string> _failedRules = [];

    /// <summary>
    /// Initializes a new instance of <see cref="RuleTrialRunner"/>.
    /// </summary>
    /// <param name="projects">Projects to analyze.</param>
    /// <param name="configuration">Configuration of rules in the projects.</param>
    /// <param name="createAnalyzerLoader">Creates a loader of analyzers that support at least one of specified rules.</param>
    public RuleTrialRunner(
        IEnumerable<Project> projects,
        RulesConfiguration configuration,
        Func<IEnumerable<string>, AnalyzerLoader> createAnalyzerLoader)
    {
        _projects = projects.ToImmutableArray();
        _configuration = configuration;
        _createAnalyzerLoader = createAnalyzerLoader;
    }

    /// <summary>
    /// Rules whose analyzer threw an exception, so the number of their findings is not reliable.
    /// </summary>
    public IReadOnlyCollection<string> FailedRules => _failedRules;

    /// <summary>
    /// Tries all values of the first required option of each rule. All options are changed at once,
    /// so the number of passes is equal to the highest number of values.
    /// </summary>
    /// <param name="rules">Rules that require an option.</param>
    /// <param name="getFiles">Gets source files where findings of a rule are counted.</param>
    public async Task<Dictionary<string, OptionValueFindings>> TryOptionValuesAsync(
        IReadOnlyCollection<RuleState> rules,
        Func<RuleState, IReadOnlyCollection<string>> getFiles,
        CancellationToken cancellationToken = default)
    {
        List<(RuleState Rule, string Key, ImmutableArray<string> Values, HashSet<string> Files)> items = rules
            .Select(f => (f, f.RequiredOptions[0], RoslynatorRules.GetValues(RoslynatorRules.Options[f.RequiredOptions[0]]), new HashSet<string>(getFiles(f))))
            .ToList();

        var results = new Dictionary<string, OptionValueFindings>();

        if (items.Count == 0)
            return results;

        List<string> ids = items.ConvertAll(f => f.Rule.Id);
        var passes = new List<ILookup<string, Finding>>();
        int passCount = items.Max(f => f.Values.Length);

        for (int i = 0; i < passCount; i++)
        {
            Dictionary<string, string> options = items
                .Where(f => i < f.Values.Length)
                .GroupBy(f => f.Key)
                .ToDictionary(f => f.Key, f => f.First().Values[i]);

            passes.Add(await RunAsync(ids, options, cancellationToken));
        }

        foreach ((RuleState rule, string key, ImmutableArray<string> values, HashSet<string> files) in items)
        {
            results.Add(
                rule.Id,
                new OptionValueFindings(
                    key,
                    values.Select((value, i) => (value, (IReadOnlyCollection<Finding>)passes[i][rule.Id].Where(f => files.Contains(f.FilePath)).ToList())).ToList()));
        }

        return results;
    }

    /// <summary>
    /// Runs rules and returns their findings. Existing configuration takes precedence over specified rules and options.
    /// </summary>
    public async Task<ILookup<string, Finding>> RunAsync(
        IReadOnlyCollection<string> ruleIds,
        IReadOnlyDictionary<string, string> options,
        CancellationToken cancellationToken = default)
    {
        // The same file can be included in more projects.
        var findings = new HashSet<(string Id, Finding Finding)>();

        if (ruleIds.Count > 0)
        {
            string content = CreateConfig(ruleIds, options);

            var codeAnalyzer = new CodeAnalyzer(
                _createAnalyzerLoader(ruleIds),
                options: new CodeAnalyzerOptions(severityLevel: DiagnosticSeverity.Hidden, supportedDiagnosticIds: ruleIds));

            foreach (Project project in _projects)
            {
                Project trialProject = ProjectConfigEditor.WithConfigFile(
                    project,
                    Path.Combine(Path.GetDirectoryName(project.FilePath), ConfigFileName),
                    content);

                foreach (Diagnostic diagnostic in await codeAnalyzer.GetAnalyzerDiagnosticsAsync(trialProject, (_, analyzer, _) => OnAnalyzerFailed(analyzer), cancellationToken))
                {
                    string path = diagnostic.Location.SourceTree?.FilePath;

                    if (path is not null
                        && _configuration.IsSourceFile(path))
                    {
                        findings.Add((diagnostic.Id, new Finding(path, diagnostic.Location.SourceSpan.Start)));
                    }
                }
            }
        }

        return findings.ToLookup(f => f.Id, f => f.Finding);
    }

    // Analyzers are executed concurrently
    private void OnAnalyzerFailed(DiagnosticAnalyzer analyzer)
    {
        lock (_failedRules)
            _failedRules.UnionWith(analyzer.SupportedDiagnostics.Select(f => f.Id));
    }

    // Global config with the lowest level is overridden by any other configuration.
    private static string CreateConfig(IEnumerable<string> ruleIds, IReadOnlyDictionary<string, string> options)
    {
        var sb = new StringBuilder();

        sb.Append("is_global = true\n");
        sb.Append($"global_level = {int.MinValue}\n");

        foreach (string id in ruleIds)
            sb.Append($"dotnet_diagnostic.{id}.severity = suggestion\n");

        foreach (KeyValuePair<string, string> option in options)
            sb.Append($"{option.Key} = {option.Value}\n");

        return sb.ToString();
    }
}
