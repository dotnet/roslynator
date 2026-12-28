// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Diagnostics.Telemetry;
using Roslynator.Host.Mef;
using static Roslynator.Logger;

namespace Roslynator.Diagnostics;

internal class CodeAnalyzer
{
    private readonly AnalyzerLoader _analyzerLoader;

    internal static readonly TimeSpan MinimalExecutionTime = TimeSpan.FromMilliseconds(1);

    public CodeAnalyzer(
        AnalyzerLoader analyzerLoader,
        IFormatProvider? formatProvider = null,
        CodeAnalyzerOptions? options = null)
    {
        _analyzerLoader = analyzerLoader;

        FormatProvider = formatProvider;
        Options = options ?? CodeAnalyzerOptions.Default;
    }

    public IFormatProvider? FormatProvider { get; }

    public CodeAnalyzerOptions Options { get; }

    public async Task<ImmutableArray<ProjectAnalysisResult>> AnalyzeSolutionAsync(
        Solution solution,
        Func<Project, bool> predicate,
        CancellationToken cancellationToken = default)
    {
        foreach (string id in Options.IgnoredDiagnosticIds.OrderBy(f => f))
            WriteLine($"Ignore diagnostic '{id}'", Verbosity.Diagnostic);

        ImmutableArray<ProjectId> projectIds = solution
            .GetProjectDependencyGraph()
            .GetTopologicallySortedProjects(cancellationToken)
            .ToImmutableArray();

        WriteLine($"Analyze solution '{solution.FilePath}'", ConsoleColors.Cyan, Verbosity.Minimal);

        var results = new List<ProjectAnalysisResult>();

        Stopwatch stopwatch = Stopwatch.StartNew();

        TimeSpan lastElapsed = TimeSpan.Zero;

        for (int i = 0; i < projectIds.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Project project = solution.GetProject(projectIds[i])!;

            if (predicate is null || predicate(project))
            {
                WriteLine($"Analyze '{project.Name}' {$"{i + 1}/{projectIds.Length}"}", Verbosity.Minimal);

                ProjectAnalysisResult result = await AnalyzeProjectCoreAsync(project, cancellationToken).ConfigureAwait(false);

                results.Add(result);
            }
            else
            {
                WriteLine($"Skipping '{project.Name}' {$"{i + 1}/{projectIds.Length}"}", ConsoleColors.DarkGray, Verbosity.Minimal);
            }

            lastElapsed = stopwatch.Elapsed;
        }

        stopwatch.Stop();

        LogHelpers.WriteElapsedTime($"Analyzed solution '{solution.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);

        if (results.Count > 0)
            WriteProjectAnalysisResults(results);

        return results.ToImmutableArray();
    }

    public async Task<ProjectAnalysisResult> AnalyzeProjectAsync(Project project, CancellationToken cancellationToken = default)
    {
        WriteLine($"Analyze '{project.Name}'", ConsoleColors.Cyan, Verbosity.Minimal);

        Stopwatch stopwatch = Stopwatch.StartNew();

        ProjectAnalysisResult result = await AnalyzeProjectCoreAsync(project, cancellationToken).ConfigureAwait(false);

        stopwatch.Stop();

        LogHelpers.WriteElapsedTime($"Analyzed project '{project.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);

        WriteProjectAnalysisResults(new ProjectAnalysisResult[] { result });

        return result;
    }

    /// <summary>
    /// Gets diagnostics reported by analyzers without writing them to the output.
    /// </summary>
    public async Task<ImmutableArray<Diagnostic>> GetAnalyzerDiagnosticsAsync(
        Project project,
        Action<Exception, DiagnosticAnalyzer, Diagnostic> onAnalyzerException,
        CancellationToken cancellationToken = default)
    {
        ImmutableArray<DiagnosticAnalyzer> analyzers = _analyzerLoader.GetAnalyzers(project);

        if (analyzers.IsEmpty)
            return ImmutableArray<Diagnostic>.Empty;

        Compilation compilation = (await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false))!;

        ImmutableArray<Diagnostic> diagnostics = await CreateCompilationWithAnalyzers(project, compilation, analyzers, onAnalyzerException)
            .GetAnalyzerDiagnosticsAsync(cancellationToken)
            .ConfigureAwait(false);

        return FilterDiagnostics(diagnostics.Where(f => !f.IsAnalyzerExceptionDiagnostic()), project, cancellationToken).ToImmutableArray();
    }

    private CompilationWithAnalyzers CreateCompilationWithAnalyzers(
        Project project,
        Compilation compilation,
        ImmutableArray<DiagnosticAnalyzer> analyzers,
        Action<Exception, DiagnosticAnalyzer, Diagnostic>? onAnalyzerException = null)
    {
        var options = new CompilationWithAnalyzersOptions(
            options: project.AnalyzerOptions,
            onAnalyzerException: onAnalyzerException,
            concurrentAnalysis: Options.ConcurrentAnalysis,
            logAnalyzerExecutionTime: Options.LogAnalyzerExecutionTime,
            reportSuppressedDiagnostics: Options.ReportSuppressedDiagnostics);

        return new CompilationWithAnalyzers(compilation, analyzers, options);
    }

    private async Task<ProjectAnalysisResult> AnalyzeProjectCoreAsync(Project project, CancellationToken cancellationToken = default)
    {
        if (!MefWorkspaceServices.Default.SupportedLanguages.Contains(project.Language))
        {
            WriteLine($"  Language '{project.Language}' is not supported.", ConsoleColors.DarkGray, Verbosity.Normal);
            return ProjectAnalysisResult.Create(project);
        }

        if (!project.SupportsCompilation)
        {
            WriteLine("  Project does not support compilation", ConsoleColors.DarkGray, Verbosity.Normal);
            return ProjectAnalysisResult.Create(project);
        }

        ImmutableArray<DiagnosticAnalyzer> analyzers = _analyzerLoader.GetAnalyzers(project: project);

        // Suppressors do not report diagnostics on their own
        bool hasAnalyzers = analyzers.Any(f => f is not DiagnosticSuppressor);

        if (!hasAnalyzers)
            WriteLine($"  No analyzers found to analyze '{project.Name}'", ConsoleColors.DarkGray, Verbosity.Normal);

        if (hasAnalyzers
            || !Options.IgnoreCompilerDiagnostics)
        {
            return await AnalyzeProjectCoreAsync(project, analyzers, cancellationToken).ConfigureAwait(false);
        }

        return ProjectAnalysisResult.Create(project);
    }

    private async Task<ProjectAnalysisResult> AnalyzeProjectCoreAsync(Project project, ImmutableArray<DiagnosticAnalyzer> analyzers, CancellationToken cancellationToken = default)
    {
        LogHelpers.WriteUsedAnalyzers(analyzers, null, Options, ConsoleColors.DarkGray, Verbosity.Diagnostic);

        cancellationToken.ThrowIfCancellationRequested();

        Compilation compilation = (await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false))!;

        var suppressorExceptions = new ConcurrentQueue<Diagnostic>();

        ImmutableArray<Diagnostic> compilerDiagnostics = (Options.IgnoreCompilerDiagnostics)
            ? ImmutableArray<Diagnostic>.Empty
            : await compilation.GetCompilerDiagnosticsAsync(
                // Compilation.GetDiagnostics does not apply suppressors, so its result already contains diagnostics that would be suppressed.
                (Options.ReportSuppressedDiagnostics) ? ImmutableArray<DiagnosticAnalyzer>.Empty : analyzers,
                project.AnalyzerOptions,
                Options.ConcurrentAnalysis,
                f => suppressorExceptions.Enqueue(f),
                cancellationToken)
                .ConfigureAwait(false);

        compilerDiagnostics = FilterDiagnostics(compilerDiagnostics, project, cancellationToken).ToImmutableArray();

        ImmutableArray<Diagnostic> diagnostics = ImmutableArray<Diagnostic>.Empty;

        ImmutableDictionary<DiagnosticAnalyzer, AnalyzerTelemetryInfo> telemetry = ImmutableDictionary<DiagnosticAnalyzer, AnalyzerTelemetryInfo>.Empty;

        if (analyzers.Any())
        {
            CompilationWithAnalyzers compilationWithAnalyzers = CreateCompilationWithAnalyzers(project, compilation, analyzers);

            if (Options.LogAnalyzerExecutionTime)
            {
                AnalysisResult analysisResult = await compilationWithAnalyzers.GetAnalysisResultAsync(cancellationToken).ConfigureAwait(false);

                diagnostics = analysisResult.GetAllDiagnostics();
                telemetry = analysisResult.AnalyzerTelemetryInfo;
            }
            else
            {
                diagnostics = await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        if (!suppressorExceptions.IsEmpty)
        {
            // The same exception can be also reported by the analysis above
            var messages = new HashSet<string>(diagnostics.Where(f => f.IsAnalyzerExceptionDiagnostic()).Select(f => f.GetMessage(FormatProvider)));

            diagnostics = diagnostics.AddRange(suppressorExceptions.Where(f => messages.Add(f.GetMessage(FormatProvider))));
        }

        string projectDirectoryPath = Path.GetDirectoryName(project.FilePath);

        LogHelpers.WriteDiagnostics(FilterDiagnostics(diagnostics.Where(f => f.IsAnalyzerExceptionDiagnostic()), project, cancellationToken).ToImmutableArray(), baseDirectoryPath: projectDirectoryPath, formatProvider: FormatProvider, indentation: "  ", verbosity: Verbosity.Detailed);
#if DEBUG
        if (ConsoleOut.Verbosity >= Verbosity.Detailed
            && diagnostics.Any(f => f.IsAnalyzerExceptionDiagnostic()))
        {
            Console.Write("Stop (Y/N)? ");

            if (char.ToUpperInvariant((char)Console.Read()) == 'Y')
                throw new OperationCanceledException();
        }
#endif
        diagnostics = FilterDiagnostics(diagnostics.Where(f => !f.IsAnalyzerExceptionDiagnostic()), project, cancellationToken).ToImmutableArray();

        LogHelpers.WriteDiagnostics(compilerDiagnostics, baseDirectoryPath: projectDirectoryPath, formatProvider: FormatProvider, indentation: "  ", verbosity: Verbosity.Normal);

        LogHelpers.WriteDiagnostics(diagnostics, baseDirectoryPath: projectDirectoryPath, formatProvider: FormatProvider, indentation: "  ", verbosity: Verbosity.Normal);

        return ProjectAnalysisResult.Create(project, compilerDiagnostics, diagnostics, telemetry, FormatProvider);
    }

    private IEnumerable<Diagnostic> FilterDiagnostics(IEnumerable<Diagnostic> diagnostics, Project project, CancellationToken cancellationToken = default)
    {
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (diagnostic.IsEffective(Options, project.CompilationOptions, cancellationToken))
            {
                if (diagnostic.Descriptor.CustomTags.Contains(WellKnownDiagnosticTags.Compiler))
                {
                    Debug.Assert(diagnostic.Id.StartsWith("CS", "VB", StringComparison.Ordinal), diagnostic.Id);

                    SyntaxTree? tree = diagnostic.Location.SourceTree;

                    if (tree is null
                        || Options.FileSystemFilter?.IsMatch(tree.FilePath) != false)
                    {
                        if (tree is null
                            || !GeneratedCodeUtility.IsGeneratedCode(tree, f => MefWorkspaceServices.Default.GetService<ISyntaxFactsService>(tree.Options.Language)!.IsComment(f), cancellationToken))
                        {
                            yield return diagnostic;
                        }
                    }
                }
                else if (Options.ReportNotConfigurable
                    || !diagnostic.Descriptor.CustomTags.Contains(WellKnownDiagnosticTags.NotConfigurable))
                {
                    SyntaxTree? tree = diagnostic.Location.SourceTree;

                    if (tree is null
                        || Options.FileSystemFilter?.IsMatch(tree.FilePath) != false)
                    {
                        yield return diagnostic;
                    }
                }
            }
        }
    }

    private void WriteProjectAnalysisResults(IList<ProjectAnalysisResult> results)
    {
        if (Options.LogAnalyzerExecutionTime)
            WriteExecutionTime();

        int totalCount = results.Sum(f => f.Diagnostics.Length + f.CompilerDiagnostics.Length);

        if (totalCount > 0)
        {
            WriteLine(Verbosity.Normal);

            Dictionary<DiagnosticDescriptor, int> diagnosticsByDescriptor = results
                .SelectMany(f => f.Diagnostics.Concat(f.CompilerDiagnostics))
                .GroupBy(f => f.Descriptor, DiagnosticDescriptorComparer.Id)
                .ToDictionary(f => f.Key, f => f.Count());

            int maxCountLength = Math.Max(totalCount.ToString().Length, diagnosticsByDescriptor.Max(f => f.Value.ToString().Length));
            int maxIdLength = diagnosticsByDescriptor.Max(f => f.Key.Id.Length);

            foreach (KeyValuePair<DiagnosticDescriptor, int> kvp in diagnosticsByDescriptor.OrderBy(f => f.Key.Id))
            {
                WriteLine($"{kvp.Value.ToString().PadLeft(maxCountLength)} {kvp.Key.Id.PadRight(maxIdLength)} {kvp.Key.Title}", Verbosity.Normal);
            }
        }

        WriteLine(Verbosity.Minimal);
        WriteLine($"{totalCount} {((totalCount == 1) ? "diagnostic" : "diagnostics")} found", ConsoleColors.Green, Verbosity.Minimal);

        void WriteExecutionTime()
        {
            var telemetryInfos = new Dictionary<DiagnosticAnalyzer, AnalyzerTelemetryInfo>();

            foreach (ProjectAnalysisResult result in results)
            {
                foreach (KeyValuePair<DiagnosticAnalyzer, AnalyzerTelemetryInfo> kvp in result.Telemetry)
                {
                    DiagnosticAnalyzer analyzer = kvp.Key;

                    if (!telemetryInfos.TryGetValue(analyzer, out AnalyzerTelemetryInfo telemetryInfo))
                        telemetryInfo = new AnalyzerTelemetryInfo();

                    telemetryInfo.Add(kvp.Value);

                    telemetryInfos[analyzer] = telemetryInfo;
                }
            }

            using (IEnumerator<KeyValuePair<DiagnosticAnalyzer, AnalyzerTelemetryInfo>> en = telemetryInfos
                .Where(f => f.Value.ExecutionTime >= MinimalExecutionTime)
                .OrderByDescending(f => f.Value.ExecutionTime)
                .GetEnumerator())
            {
                if (en.MoveNext())
                {
                    WriteLine(Verbosity.Minimal);

                    do
                    {
                        WriteLine($"{en.Current.Value.ExecutionTime:mm\\:ss\\.fff} '{en.Current.Key.GetType().FullName}'", Verbosity.Minimal);
                    }
                    while (en.MoveNext());
                }
            }
        }
    }
}
