// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public static class DiagnosticsExtensionsTests
{
    private static readonly DiagnosticDescriptor _enabledDescriptor = CreateDescriptor(isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor _disabledDescriptor = CreateDescriptor(isEnabledByDefault: false);

    // CompilationWithAnalyzers is used directly because DiagnosticVerifier adds the tested rule to SpecificDiagnosticOptions.
    [Theory]
    [InlineData(null, ReportDiagnostic.Suppress, null)]
    [InlineData(ReportDiagnostic.Default, ReportDiagnostic.Suppress, null)]
    [InlineData(ReportDiagnostic.Suppress, ReportDiagnostic.Warn, null)]
    [InlineData(ReportDiagnostic.Warn, ReportDiagnostic.Suppress, DiagnosticSeverity.Warning)]
    [InlineData(ReportDiagnostic.Error, ReportDiagnostic.Suppress, DiagnosticSeverity.Error)]
    public static async Task Analyzer_CommandLineTakesPrecedenceOverSyntaxTree(
        ReportDiagnostic? commandLineValue,
        ReportDiagnostic? treeValue,
        DiagnosticSeverity? expectedSeverity)
    {
        const string source = @"
using System;

class C
{
    void M()
    {
        Changed += new EventHandler(OnChanged);
    }

    void OnChanged(object sender, EventArgs e) { }

    event EventHandler Changed;
}
";
        DiagnosticDescriptor descriptor = DiagnosticRules.RemoveRedundantDelegateCreation;

        CSharpCompilation compilation = CSharpCompilation.Create(
            "Test",
            new[] { CSharpSyntaxTree.ParseText(source) },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            CreateOptions(descriptor.Id, commandLineValue, treeValue, globalValue: null));

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new RemoveRedundantDelegateCreationAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        ImmutableArray<Diagnostic> actual = diagnostics.RemoveAll(f => f.Id != descriptor.Id);

        if (expectedSeverity is null)
        {
            Assert.Empty(actual);
        }
        else
        {
            Assert.Equal(expectedSeverity, Assert.Single(actual).Severity);
        }
    }

    [Theory]
    // command line enables the rule
    [InlineData(ReportDiagnostic.Warn, ReportDiagnostic.Suppress, null, true, true)]
    [InlineData(ReportDiagnostic.Error, ReportDiagnostic.Suppress, null, true, true)]
    [InlineData(ReportDiagnostic.Error, ReportDiagnostic.Default, null, true, true)]
    [InlineData(ReportDiagnostic.Error, null, ReportDiagnostic.Suppress, true, true)]
    // command line suppresses the rule
    [InlineData(ReportDiagnostic.Suppress, ReportDiagnostic.Warn, null, false, false)]
    [InlineData(ReportDiagnostic.Suppress, null, null, false, false)]
    [InlineData(ReportDiagnostic.Suppress, null, ReportDiagnostic.Warn, false, false)]
    // WarningsNotAsErrors
    [InlineData(ReportDiagnostic.Default, null, null, true, true)]
    [InlineData(ReportDiagnostic.Default, ReportDiagnostic.Suppress, null, false, false)]
    [InlineData(ReportDiagnostic.Default, ReportDiagnostic.Warn, null, true, true)]
    [InlineData(ReportDiagnostic.Default, null, ReportDiagnostic.Warn, true, true)]
    [InlineData(ReportDiagnostic.Default, null, ReportDiagnostic.Suppress, false, false)]
    // 'Default' enables a rule that is disabled by default
    [InlineData(null, ReportDiagnostic.Default, null, true, true)]
    [InlineData(null, null, ReportDiagnostic.Default, true, true)]
    // command line is not specified
    [InlineData(null, null, null, true, false)]
    [InlineData(null, ReportDiagnostic.Suppress, ReportDiagnostic.Warn, false, false)]
    [InlineData(null, ReportDiagnostic.Warn, ReportDiagnostic.Suppress, true, true)]
    [InlineData(null, null, ReportDiagnostic.Suppress, false, false)]
    [InlineData(null, null, ReportDiagnostic.Warn, true, true)]
    public static void IsEffective(
        ReportDiagnostic? commandLineValue,
        ReportDiagnostic? treeValue,
        ReportDiagnostic? globalValue,
        bool expectedWhenEnabledByDefault,
        bool expectedWhenDisabledByDefault)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText("");
        CSharpCompilationOptions options = CreateOptions(_enabledDescriptor.Id, commandLineValue, treeValue, globalValue);

        Assert.Equal(expectedWhenEnabledByDefault, _enabledDescriptor.IsEffective(tree, options));
        Assert.Equal(expectedWhenDisabledByDefault, _disabledDescriptor.IsEffective(tree, options));
    }

    [Theory]
    [InlineData(ReportDiagnostic.Error, ReportDiagnostic.Suppress, null, ReportDiagnostic.Error)]
    [InlineData(ReportDiagnostic.Error, ReportDiagnostic.Default, null, ReportDiagnostic.Error)]
    [InlineData(ReportDiagnostic.Suppress, ReportDiagnostic.Warn, ReportDiagnostic.Warn, ReportDiagnostic.Suppress)]
    [InlineData(ReportDiagnostic.Default, null, null, ReportDiagnostic.Info)]
    [InlineData(ReportDiagnostic.Default, ReportDiagnostic.Suppress, ReportDiagnostic.Warn, ReportDiagnostic.Suppress)]
    [InlineData(ReportDiagnostic.Default, null, ReportDiagnostic.Warn, ReportDiagnostic.Warn)]
    [InlineData(null, ReportDiagnostic.Suppress, ReportDiagnostic.Warn, ReportDiagnostic.Suppress)]
    [InlineData(null, null, ReportDiagnostic.Warn, ReportDiagnostic.Warn)]
    [InlineData(null, null, null, ReportDiagnostic.Info)]
    public static void GetEffectiveSeverity(
        ReportDiagnostic? commandLineValue,
        ReportDiagnostic? treeValue,
        ReportDiagnostic? globalValue,
        ReportDiagnostic expected)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText("");
        CSharpCompilationOptions options = CreateOptions(_enabledDescriptor.Id, commandLineValue, treeValue, globalValue);

        Assert.Equal(expected, _enabledDescriptor.GetEffectiveSeverity(tree, options));
    }

    private static DiagnosticDescriptor CreateDescriptor(bool isEnabledByDefault)
    {
        return new(
            id: "TEST0001",
            title: "",
            messageFormat: "",
            category: "",
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: isEnabledByDefault);
    }

    private static CSharpCompilationOptions CreateOptions(
        string id,
        ReportDiagnostic? commandLineValue,
        ReportDiagnostic? treeValue,
        ReportDiagnostic? globalValue)
    {
        CSharpCompilationOptions options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            .WithSyntaxTreeOptionsProvider(new TestSyntaxTreeOptionsProvider(id, treeValue, globalValue));

        return (commandLineValue is not null)
            ? options.WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic>() { [id] = commandLineValue.Value })
            : options;
    }

    private class TestSyntaxTreeOptionsProvider : SyntaxTreeOptionsProvider
    {
        private readonly string _id;
        private readonly ReportDiagnostic? _treeValue;
        private readonly ReportDiagnostic? _globalValue;

        public TestSyntaxTreeOptionsProvider(string id, ReportDiagnostic? treeValue, ReportDiagnostic? globalValue)
        {
            _id = id;
            _treeValue = treeValue;
            _globalValue = globalValue;
        }

        public override GeneratedKind IsGenerated(SyntaxTree tree, CancellationToken cancellationToken)
        {
            return GeneratedKind.NotGenerated;
        }

        public override bool TryGetDiagnosticValue(SyntaxTree tree, string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            return TryGetValue(diagnosticId, _treeValue, out severity);
        }

        public override bool TryGetGlobalDiagnosticValue(string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            return TryGetValue(diagnosticId, _globalValue, out severity);
        }

        private bool TryGetValue(string diagnosticId, ReportDiagnostic? value, out ReportDiagnostic severity)
        {
            severity = value ?? ReportDiagnostic.Default;

            return value is not null
                && diagnosticId == _id;
        }
    }
}
