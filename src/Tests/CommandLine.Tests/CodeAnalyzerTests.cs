// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Diagnostics;
using Xunit;

namespace Roslynator.CommandLine.Tests;

[Collection(nameof(FixCommandTests))] // Both classes replace Console.In
public class CodeAnalyzerTests
{
    private const string Source = @"class C
{
    private int _suppressed;
    private int _reported;
#pragma warning disable CS0649
    private int _pragma;
#pragma warning restore CS0649
    int M() => _suppressed + _reported + _pragma;
}
";

    private const string SourceWithThrowingSuppressor = @"class C
{
    private int _throw;
    int M() => _throw;
}
";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompilerDiagnostic_Suppressed_IsNotReported(bool logAnalyzerExecutionTime)
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(logAnalyzerExecutionTime: logAnalyzerExecutionTime));

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 3));
        VerifyDiagnostics(result.Diagnostics, ("RCS9999", 0));
        Assert.Equal(logAnalyzerExecutionTime, result.Telemetry.Any());
    }

    [Fact]
    public async Task CompilerDiagnostic_Suppressed_IsNotReportedWithIgnoredDiagnostics()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(ignoredDiagnosticIds: ["RCS9999"]));

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 3));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task CompilerDiagnostic_Suppressed_IsNotReportedWithSupportedDiagnostics()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(supportedDiagnosticIds: ["CS0649"]));

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 3));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task CompilerDiagnostic_Suppressed_IsReportedWithReportSuppressedDiagnostics()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(reportSuppressedDiagnostics: true));

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 2), ("CS0649", 3));
        VerifyDiagnostics(result.Diagnostics, ("RCS9999", 0));
    }

    [Fact]
    public async Task CompilerDiagnostics_Ignored_AreNotReported()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(ignoreCompilerDiagnostics: true));

        Assert.Empty(result.CompilerDiagnostics);
        VerifyDiagnostics(result.Diagnostics, ("RCS9999", 0));
    }

    [Fact]
    public async Task CompilerDiagnostics_NoAnalyzers_AreReported()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(Source, new CodeAnalyzerOptions(), loadAnalyzers: false);

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 2), ("CS0649", 3));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task CompilerDiagnostic_SuppressorThrows_IsReported()
    {
        ProjectAnalysisResult result = await AnalyzeAsync(SourceWithThrowingSuppressor, new CodeAnalyzerOptions());

        VerifyDiagnostics(result.CompilerDiagnostics, ("CS0649", 2));
        VerifyDiagnostics(result.Diagnostics, ("RCS9999", 0));
    }

    private static void VerifyDiagnostics(ImmutableArray<DiagnosticInfo> diagnostics, params (string id, int line)[] expected)
    {
        (string, int)[] actual = diagnostics
            .Select(f => (f.Descriptor.Id, f.LineSpan.StartLinePosition.Line))
            .Order()
            .ToArray();

        Assert.Equal<(string, int)[]>(expected, actual);
    }

    private static async Task<ProjectAnalysisResult> AnalyzeAsync(string source, CodeAnalyzerOptions options, bool loadAnalyzers = true)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: "A.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        project = workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(project.Id),
            "Test.cs",
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
            filePath: Path.Combine(Path.GetTempPath(), "Test.cs")))
            .Project;

        AnalyzerAssembly[] assemblies = (loadAnalyzers)
            ? [AnalyzerAssembly.Load(typeof(CodeAnalyzerTests).Assembly)]
            : [];

        var codeAnalyzer = new CodeAnalyzer(new AnalyzerLoader(assemblies, options), options: options);

        TextReader originalIn = Console.In;

        try
        {
            // Debug build of CodeAnalyzer asks whether to stop.
            Console.SetIn(new StringReader("N"));

            return await codeAnalyzer.AnalyzeProjectAsync(project);
        }
        finally
        {
            Console.SetIn(originalIn);
        }
    }

#pragma warning disable RS1036, RS1038, RS1041, RS2008 // Rules for projects that ship analyzers
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    private sealed class FieldSuppressor : DiagnosticSuppressor
    {
        private static readonly SuppressionDescriptor _descriptor = new("TESTSPR0001", "CS0649", "Test");

        public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [_descriptor];

        public override void ReportSuppressions(SuppressionAnalysisContext context)
        {
            foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            {
                string message = diagnostic.GetMessage();

                if (message.Contains("_throw", StringComparison.Ordinal))
                    throw new InvalidOperationException();

                if (message.Contains("_suppressed", StringComparison.Ordinal))
                    context.ReportSuppression(Suppression.Create(_descriptor, diagnostic));
            }
        }
    }

    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    private sealed class TypeAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor _descriptor = new("RCS9999", "Test", "Test", "Test", DiagnosticSeverity.Warning, isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [_descriptor];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

            context.RegisterSymbolAction(
                f => f.ReportDiagnostic(Diagnostic.Create(_descriptor, f.Symbol.Locations[0])),
                SymbolKind.NamedType);
        }
    }
#pragma warning restore RS1036, RS1038, RS1041, RS2008
}
