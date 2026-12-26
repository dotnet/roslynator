// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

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
    // RCS1047FadeOut is not configurable, so it would be reported if the analysis of RCS1047 was not skipped.
    [Fact]
    public async Task Test_OnlyRCS1046Enabled()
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
                SourceText.From(@"
root = true

[*.cs]
dotnet_diagnostic.RCS1046.severity = warning
dotnet_diagnostic.RCS1047.severity = none
"),
                filePath: "/.editorconfig")
            .Project;

        Compilation compilation = await project.GetCompilationAsync();

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new AsyncSuffixAnalyzer()), project.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync();

        Assert.Equal(new[] { "RCS1046" }, diagnostics.Select(f => f.Id));
    }
}
