// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

// DiagnosticVerifier is not used because it always enables the tested rule in SpecificDiagnosticOptions.
public class AsyncSuffixAnalyzerSeverityTests
{
    // RCS1047FadeOut is not configurable, so it is reported whenever the analysis of RCS1047 is not skipped.
    [Theory]
    [InlineData("", "RCS1047", "RCS1047FadeOut")]
    [InlineData("dotnet_diagnostic.RCS1047.severity = none")]
    [InlineData("dotnet_diagnostic.RCS1046.severity = warning", "RCS1046", "RCS1047", "RCS1047FadeOut")]
    [InlineData("dotnet_diagnostic.RCS1046.severity = warning\ndotnet_diagnostic.RCS1047.severity = none", "RCS1046")]
    [InlineData("dotnet_analyzer_diagnostic.category-roslynator.severity = none\ndotnet_diagnostic.RCS1046.severity = warning", "RCS1046", "RCS1047FadeOut")]
    public async Task Test_EditorConfigSeverity(string options, params string[] expectedIds)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace.CurrentSolution
            .AddProject("Test", "Test", LanguageNames.CSharp)
            .WithMetadataReferences(CSharpTestOptions.Default.MetadataReferences)
            .WithCompilationOptions(CSharpTestOptions.Default.CompilationOptions)
            .AddDocument(
                "Test.cs",
                SourceText.From(@"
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
"),
                filePath: "/Test.cs")
            .Project
            .AddAnalyzerConfigDocument(
                ".editorconfig",
                SourceText.From("root = true\n\n[*.cs]\n" + options),
                filePath: "/.editorconfig")
            .Project;

        Compilation compilation = await project.GetCompilationAsync();

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new AsyncSuffixAnalyzer()), project.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync();

        Assert.Equal(expectedIds, diagnostics.Select(f => f.Id).OrderBy(f => f, StringComparer.Ordinal));
    }
}
