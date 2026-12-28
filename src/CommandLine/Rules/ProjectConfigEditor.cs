// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Changes config files of a project in memory. Files on a disk are not changed.
/// </summary>
internal static class ProjectConfigEditor
{
    public static Project WithConfigFile(Project project, string path, string content)
    {
        SourceText text = SourceText.From(content);

        AnalyzerConfigDocument document = project.AnalyzerConfigDocuments.FirstOrDefault(f => f.FilePath == path);

        return (document is not null)
            ? project.Solution.WithAnalyzerConfigDocumentText(document.Id, text).GetProject(project.Id)
            : project.AddAnalyzerConfigDocument(Path.GetFileName(path), text, filePath: path).Project;
    }

    /// <summary>
    /// Applies edits to projects that use changed files. A file that does not exist is added to all projects.
    /// </summary>
    public static IEnumerable<Project> ApplyEdits(IEnumerable<Project> projects, RulesConfiguration configuration, IEnumerable<ConfigFileEdit> edits)
    {
        List<(string Path, string Content, bool Exists)> files = edits
            .GroupBy(f => f.FilePath)
            .Select(f =>
            {
                ConfigFile file = configuration.Files.FirstOrDefault(file => file.Path == f.Key);

                return (f.Key, (file ?? ConfigFile.Parse(f.Key, "")).ApplyEdits(f), file is not null);
            })
            .ToList();

        foreach (Project project in projects)
        {
            Project newProject = project;

            foreach ((string path, string content, bool exists) in files)
            {
                if (!exists
                    || project.AnalyzerConfigDocuments.Any(f => f.FilePath == path))
                {
                    newProject = WithConfigFile(newProject, path, content);
                }
            }

            yield return newProject;
        }
    }

    /// <summary>
    /// Finds existing severities and options whose effective value would be changed by edits.
    /// It can happen if a new entry follows the existing one or if the existing one is in .globalconfig.
    /// </summary>
    /// <returns>Source files grouped by id of a rule or by key of an option.</returns>
    public static async Task<ILookup<string, string>> FindOverridesAsync(
        IReadOnlyList<Project> projects,
        RulesConfiguration configuration,
        IReadOnlyCollection<ConfigFileEdit> edits,
        CancellationToken cancellationToken = default)
    {
        var overrides = new HashSet<(string Key, string FilePath)>();

        List<DiagnosticDescriptor> descriptors = edits
            .Select(f => configuration.GetRuleId(f))
            .Where(f => f is not null)
            .Distinct()
            .Select(f => (configuration.TryGetRule(f, out RuleState rule)) ? rule.Descriptor : null)
            .Where(f => f is not null)
            .ToList();

        List<string> options = edits
            .Where(f => f.Key is not null && f.RuleId is null)
            .Select(f => f.Key)
            .Distinct()
            .ToList();

        int i = 0;

        foreach (Project newProject in ApplyEdits(projects, configuration, edits))
        {
            Project project = projects[i++];

            foreach (Document document in project.Documents.Where(f => f.FilePath is not null && configuration.IsSourceFile(f.FilePath)))
            {
                SyntaxTree tree = await document.GetSyntaxTreeAsync(cancellationToken);
                SyntaxTree newTree = await newProject.GetDocument(document.Id).GetSyntaxTreeAsync(cancellationToken);
                AnalyzerConfigOptions configOptions = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
                AnalyzerConfigOptions newConfigOptions = newProject.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(newTree);

                foreach (DiagnosticDescriptor descriptor in descriptors)
                {
                    ReportDiagnostic? severity = RulesConfiguration.GetConfiguredSeverity(descriptor, tree, project, cancellationToken);

                    if (severity is not null
                        && severity != RulesConfiguration.GetConfiguredSeverity(descriptor, newTree, newProject, cancellationToken))
                    {
                        overrides.Add((descriptor.Id, document.FilePath));
                    }
                }

                foreach (string key in options)
                {
                    if (configOptions.TryGetValue(key, out string value)
                        && newConfigOptions.TryGetValue(key, out string newValue)
                        && !string.Equals(value, newValue, StringComparison.OrdinalIgnoreCase))
                    {
                        overrides.Add((key, document.FilePath));
                    }
                }
            }
        }

        return overrides.ToLookup(f => f.Key, f => f.FilePath);
    }
}
