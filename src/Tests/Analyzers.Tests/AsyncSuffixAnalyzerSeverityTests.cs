// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

// These tests do not use DiagnosticVerifier because it always enables the tested rule in SpecificDiagnosticOptions,
// which takes precedence over EditorConfig.
public class AsyncSuffixAnalyzerSeverityTests
{
    private const string RCS1046 = DiagnosticIdentifiers.AsynchronousMethodNameShouldEndWithAsync;
    private const string RCS1047 = DiagnosticIdentifiers.NonAsynchronousMethodNameShouldNotEndWithAsync;

    // This diagnostic is not configurable so the compiler never filters it out.
    // Its absence proves that the analysis of RCS1047 has been skipped.
    private const string RCS1047FadeOut = RCS1047 + "FadeOut";

    private const string Category = "dotnet_analyzer_diagnostic.category-roslynator.severity";
    private const string AllAnalyzers = "dotnet_analyzer_diagnostic.severity";
    private const string Rule1046 = "dotnet_diagnostic.RCS1046.severity";
    private const string Rule1047 = "dotnet_diagnostic.RCS1047.severity";

    private const string Source = @"
using System.Threading.Tasks;

class C
{
    void FooAsync()
    {
    }

    Task Bar()
    {
        return Task.CompletedTask;
    }
}
";

    [Theory]
    // default severity
    [InlineData("", RCS1047, RCS1047FadeOut)]
    // per-rule severity
    [InlineData(Rule1047 + "=none")]
    [InlineData(Rule1046 + "=none", RCS1047, RCS1047FadeOut)]
    [InlineData(Rule1046 + "=warning", RCS1046, RCS1047, RCS1047FadeOut)]
    [InlineData(Rule1046 + "=warning;" + Rule1047 + "=none", RCS1046)]
    [InlineData(Rule1046 + "=none;" + Rule1047 + "=none")]
    // category severity
    [InlineData(Category + "=none")]
    [InlineData(Category + "=NONE")]
    [InlineData(Category + "=default", RCS1047, RCS1047FadeOut)]
    // category severity does not enable a rule that is disabled by default
    [InlineData(Category + "=warning", RCS1047, RCS1047FadeOut)]
    // category severity with a rule re-enabled
    [InlineData(Category + "=none;" + Rule1046 + "=warning", RCS1046)]
    [InlineData(Category + "=none;" + Rule1047 + "=warning", RCS1047, RCS1047FadeOut)]
    [InlineData(Category + "=none;" + Rule1046 + "=warning;" + Rule1047 + "=warning", RCS1046, RCS1047, RCS1047FadeOut)]
    [InlineData(Category + "=warning;" + Rule1047 + "=none")]
    // severity for all analyzers
    [InlineData(AllAnalyzers + "=none")]
    [InlineData(AllAnalyzers + "=none;" + Category + "=warning", RCS1047, RCS1047FadeOut)]
    [InlineData(AllAnalyzers + "=none;" + Category + "=invalid")]
    [InlineData(AllAnalyzers + "=none;" + Rule1046 + "=warning", RCS1046)]
    [InlineData(AllAnalyzers + "=none;" + Rule1047 + "=warning", RCS1047, RCS1047FadeOut)]
    [InlineData(AllAnalyzers + "=warning;" + Category + "=none")]
    public async Task Test_EditorConfig(string options, params string[] expectedIds)
    {
        await VerifyAsync("root = true\n\n[*.cs]\n" + options.Replace(';', '\n'), "/.editorconfig", expectedIds);
    }

    [Theory]
    [InlineData(Rule1047 + "=none")]
    [InlineData(Rule1046 + "=warning", RCS1046, RCS1047, RCS1047FadeOut)]
    [InlineData(Category + "=none")]
    [InlineData(Category + "=none;" + Rule1046 + "=warning", RCS1046)]
    [InlineData(Category + "=none;" + Rule1047 + "=warning", RCS1047, RCS1047FadeOut)]
    public async Task Test_GlobalConfig(string options, params string[] expectedIds)
    {
        await VerifyAsync("is_global = true\n" + options.Replace(';', '\n'), "/.globalconfig", expectedIds);
    }

    [Theory]
    [InlineData(Category + "=none", ReportDiagnostic.Warn, RCS1046, RCS1047, RCS1047FadeOut)]
    [InlineData(Rule1046 + "=none;" + Rule1047 + "=none", ReportDiagnostic.Warn, RCS1046, RCS1047, RCS1047FadeOut)]
    [InlineData(Category + "=warning", ReportDiagnostic.Suppress)]
    [InlineData("", ReportDiagnostic.Suppress)]
    public async Task Test_CommandLineOverridesEditorConfig(string options, ReportDiagnostic commandLine, params string[] expectedIds)
    {
        ImmutableDictionary<string, ReportDiagnostic> specificOptions = ImmutableDictionary<string, ReportDiagnostic>.Empty
            .Add(RCS1046, commandLine)
            .Add(RCS1047, commandLine);

        await VerifyAsync("root = true\n\n[*.cs]\n" + options.Replace(';', '\n'), "/.editorconfig", expectedIds, specificOptions);
    }

    private static async Task VerifyAsync(
        string config,
        string configPath,
        IEnumerable<string> expectedIds,
        ImmutableDictionary<string, ReportDiagnostic> specificOptions = null)
    {
        using var workspace = new AdhocWorkspace();

        CSharpTestOptions testOptions = CSharpTestOptions.Default;

        Project project = workspace.CurrentSolution
            .AddProject("Test", "Test", LanguageNames.CSharp)
            .WithMetadataReferences(testOptions.MetadataReferences)
            .WithCompilationOptions(
                testOptions.CompilationOptions.WithSpecificDiagnosticOptions(
                    specificOptions ?? ImmutableDictionary<string, ReportDiagnostic>.Empty))
            .AddDocument("Test.cs", SourceText.From(Source), filePath: "/Test.cs")
            .Project
            .AddAnalyzerConfigDocument(configPath, SourceText.From(config), filePath: configPath)
            .Project;

        Compilation compilation = await project.GetCompilationAsync();

        Assert.Empty(compilation.GetDiagnostics().Where(f => f.Severity == DiagnosticSeverity.Error));

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new AsyncSuffixAnalyzer()), project.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync();

        Assert.Equal(expectedIds, diagnostics.Select(f => f.Id).OrderBy(f => f, System.StringComparer.Ordinal));
    }
}
