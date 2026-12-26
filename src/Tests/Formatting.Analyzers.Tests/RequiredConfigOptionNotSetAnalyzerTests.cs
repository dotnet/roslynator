// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

// DiagnosticVerifier is not used because ROS0003 is reported without a location.
public class RequiredConfigOptionNotSetAnalyzerTests
{
    // ids of analyzers with a required option as defined in Analyzers.xml
    private static readonly ImmutableDictionary<string, string> _requiredOptions = GetRequiredOptions();

    [Fact]
    public async Task Test_AllRequiredOptionsMissing()
    {
        IEnumerable<string> ids = await GetReportedIdsAsync(_requiredOptions.Keys);

        Assert.Equal(_requiredOptions.Keys.Order(), ids);
    }

    [Fact]
    public async Task Test_EachRequiredOptionMissing()
    {
        foreach (string id in _requiredOptions.Keys)
            Assert.Equal(new[] { id }, await GetReportedIdsAsync(new[] { id }));
    }

    [Fact]
    public async Task Test_ThreeRequiredOptionsMissing()
    {
        var expected = new[] { "RCS0011", "RCS0015", "RCS0051" };

        Assert.Equal(expected, await GetReportedIdsAsync(expected));
    }

    [Fact]
    public async Task Test_OnlyMissingOptionsAreReported()
    {
        IEnumerable<string> ids = await GetReportedIdsAsync(
            _requiredOptions.Keys,
            _requiredOptions.Where(f => f.Key != "RCS0061").Select(f => f.Value));

        Assert.Equal(new[] { "RCS0061" }, ids);
    }

    [Fact]
    public async Task Test_NoAnalyzerEnabled()
    {
        Assert.Empty(await GetReportedIdsAsync(Enumerable.Empty<string>()));
    }

    private static async Task<IEnumerable<string>> GetReportedIdsAsync(
        IEnumerable<string> enabledIds,
        IEnumerable<string> optionKeys = null)
    {
        using var workspace = new AdhocWorkspace();

        CompilationOptions compilationOptions = CSharpTestOptions.Default.CompilationOptions;

        // disable all analyzers with a required option (some of them are enabled by default) except the specified ones
        compilationOptions = compilationOptions.WithSpecificDiagnosticOptions(
            _requiredOptions.Keys
                .ToImmutableDictionary(f => f, _ => ReportDiagnostic.Suppress)
                .SetItems(enabledIds.Select(f => new KeyValuePair<string, ReportDiagnostic>(f, ReportDiagnostic.Info)))
                .SetItem(CommonDiagnosticIdentifiers.RequiredConfigOptionNotSet, ReportDiagnostic.Info));

        string options = string.Join("\n", (optionKeys ?? Enumerable.Empty<string>()).Select(f => $"{f} = x"));

        // two documents to verify that each analyzer is reported only once per compilation
        Project project = workspace.CurrentSolution
            .AddProject("Test", "Test", LanguageNames.CSharp)
            .WithMetadataReferences(CSharpTestOptions.Default.MetadataReferences)
            .WithCompilationOptions(compilationOptions)
            .AddDocument("Test1.cs", SourceText.From("class C1 { }"), filePath: "/Test1.cs")
            .Project
            .AddDocument("Test2.cs", SourceText.From("class C2 { }"), filePath: "/Test2.cs")
            .Project
            .AddAnalyzerConfigDocument(
                ".editorconfig",
                SourceText.From($"root = true\n\n[*.cs]\n{options}\n"),
                filePath: "/.editorconfig")
            .Project;

        Compilation compilation = await project.GetCompilationAsync();

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new RequiredConfigOptionNotSetAnalyzer()), project.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync();

        Assert.All(diagnostics, f => Assert.Equal(CommonDiagnosticIdentifiers.RequiredConfigOptionNotSet, f.Id));

        // message format: Analyzer {0} requires config option to be specified: {1}
        return diagnostics
            .Select(f => f.GetMessage().Split(' ')[1])
            .Order()
            .ToList();
    }

    private static ImmutableDictionary<string, string> GetRequiredOptions()
    {
        FieldInfo field = typeof(ConfigOptions).GetField("_requiredOptions", BindingFlags.NonPublic | BindingFlags.Static);

        // any of the options is sufficient if there are more of them
        return ((ImmutableDictionary<string, string>)field.GetValue(null))
            .Where(f => f.Key.StartsWith("RCS0"))
            .ToImmutableDictionary(f => f.Key, f => f.Value.Split(" or ")[0]);
    }
}
