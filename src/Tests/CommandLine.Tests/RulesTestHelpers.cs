// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CommandLine.Rules;
using Roslynator.CSharp.Analysis;
using Roslynator.Diagnostics;
using Roslynator.Formatting;

namespace Roslynator.CommandLine.Tests;

internal static class RulesTestHelpers
{
    public static string Root { get; } = Path.Combine(Path.GetTempPath(), "repo");

    public static string GetPath(string path, string root = null) => Path.GetFullPath(Path.Combine(root ?? Root, path));

    public static Project CreateProject(
        AdhocWorkspace workspace,
        IEnumerable<(string Path, string Text)> configFiles,
        IEnumerable<(string Path, string Text)> sourceFiles,
        string noWarn = null,
        string root = null,
        string projectPath = "A.csproj")
    {
        var compilationOptions = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);

        if (noWarn is not null)
            compilationOptions = compilationOptions.WithSpecificDiagnosticOptions([new(noWarn, ReportDiagnostic.Suppress)]);

        ProjectId projectId = ProjectId.CreateNewId();

        Solution solution = workspace.CurrentSolution.AddProject(ProjectInfo.Create(
            projectId,
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: GetPath(projectPath, root),
            compilationOptions: compilationOptions,
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        foreach ((string path, string text) in sourceFiles)
            solution = solution.AddDocument(DocumentId.CreateNewId(projectId), Path.GetFileName(path), text, filePath: GetPath(path, root));

        foreach ((string path, string text) in configFiles)
            solution = solution.AddAnalyzerConfigDocument(DocumentId.CreateNewId(projectId), Path.GetFileName(path), SourceText.From(text), filePath: GetPath(path, root));

        return solution.GetProject(projectId);
    }

    /// <summary>
    /// Creates a loader of analyzers from this repository, or from this assembly if they should be replaced with test analyzers.
    /// </summary>
    public static AnalyzerLoader CreateAnalyzerLoader(IEnumerable<string> ruleIds = null, bool useTestAnalyzers = false)
    {
        Assembly[] assemblies = (useTestAnalyzers)
            ? [typeof(RulesTestHelpers).Assembly]
            : [typeof(RemoveBracesAnalyzer).Assembly, typeof(LineIsTooLongAnalyzer).Assembly];

        return new AnalyzerLoader(
            assemblies.Select(f => AnalyzerAssembly.Load(f)),
            new CodeAnalyzerOptions(ignoreAnalyzerReferences: true, supportedDiagnosticIds: ruleIds));
    }

    public static async Task<RulesConfiguration> LoadConfigurationAsync(IEnumerable<Project> projects, string[] ruleIds, bool useTestAnalyzers = false)
    {
        var configuration = new RulesConfiguration(Root);

        foreach (Project project in projects)
        {
            await configuration.AddProjectAsync(
                project,
                CreateAnalyzerLoader(useTestAnalyzers: useTestAnalyzers)
                    .GetAnalyzers(project)
                    .SelectMany(f => f.SupportedDiagnostics)
                    .Where(f => ruleIds.Contains(f.Id)));
        }

        return configuration;
    }
}
