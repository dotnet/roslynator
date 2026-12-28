// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using Xunit;

namespace Roslynator.Testing.CSharp;

[CollectionDefinition(nameof(CodeFixerTests), DisableParallelization = true)]
[Collection(nameof(CodeFixerTests))]
public class CodeFixerTests
{
    private const string UnusedVariable = "int unused;";
    private const string SuppressedVariable = "int suppressed;";
    private const string ThrowVariable = "int throwException;";

    [Theory]
    [InlineData(1)]
    [InlineData(11)]
    [InlineData(12)]
    public async Task FixProject_StopsOnCompilerErrors(int errorCount)
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(errorCount, new CodeFixerOptions());

        Assert.Equal(ProjectFixKind.CompilerError, result.Kind);
        Assert.Contains(UnusedVariable, source);
    }

    [Fact]
    public async Task FixProject_ContinuesWithoutCompilerErrors()
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(0, new CodeFixerOptions());

        Assert.Equal(ProjectFixKind.Success, result.Kind);
        Assert.DoesNotContain(UnusedVariable, source);
    }

    [Fact]
    public async Task FixProject_ContinuesWhenCompilerErrorsAreIgnored()
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(1, new CodeFixerOptions(ignoreCompilerErrors: true));

        Assert.Equal(ProjectFixKind.Success, result.Kind);
        Assert.DoesNotContain(UnusedVariable, source);
    }

    [Fact]
    public async Task FixProject_ContinuesWhenCompilerDiagnosticIdIsIgnored()
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(1, new CodeFixerOptions(ignoredCompilerDiagnosticIds: ["CS0103"]));

        Assert.Equal(ProjectFixKind.Success, result.Kind);
        Assert.DoesNotContain(UnusedVariable, source);
    }

    [Fact]
    public async Task FixProject_DoesNotFixSuppressedCompilerDiagnostic()
    {
        await VerifySuppressedVariableIsNotFixedAsync(new CodeFixerOptions());
    }

    [Fact]
    public async Task FixProject_DoesNotFixSuppressedCompilerDiagnostic_SupportedDiagnostics()
    {
        await VerifySuppressedVariableIsNotFixedAsync(new CodeFixerOptions(supportedDiagnosticIds: ["CS0168"]));
    }

    [Fact]
    public async Task FixProject_DoesNotFixSuppressedCompilerDiagnostic_IgnoredDiagnostics()
    {
        await VerifySuppressedVariableIsNotFixedAsync(new CodeFixerOptions(ignoredDiagnosticIds: ["CA1050"]));
    }

    [Fact]
    public async Task FixProject_DoesNotFixSuppressedAnalyzerDiagnostic()
    {
        const string suppressed = "int analyzer_suppressed = 0;";
        const string reported = "int analyzer_reported = 0;";

        (ProjectFixResult result, string source) = await FixProjectAsync(0, new CodeFixerOptions(), $"{suppressed} {reported}");

        Assert.Equal(ProjectFixKind.Success, result.Kind);
        Assert.Equal("RCS9999", Assert.Single(result.FixedDiagnostics).Descriptor.Id);
        Assert.Empty(result.UnfixedDiagnostics);
        Assert.Contains(suppressed, source);
        Assert.DoesNotContain(reported, source);
    }

    [Fact]
    public async Task FixProject_StopsOnSuppressedWarningReportedAsError()
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(
            0,
            new CodeFixerOptions(),
            SuppressedVariable,
            generalDiagnosticOption: ReportDiagnostic.Error);

        Assert.Equal(ProjectFixKind.CompilerError, result.Kind);
        Assert.Contains(SuppressedVariable, source);
    }

    [Fact]
    public async Task FixProject_FixesCompilerDiagnosticAndLogsExceptionWhenSuppressorThrows()
    {
        TextWriterWithVerbosity originalOut = Logger.Out;
        await using var stringWriter = new StringWriter();
        await using var writer = new TextWriterWithVerbosity(stringWriter) { Verbosity = Verbosity.Diagnostic };

        try
        {
            Logger.Out = writer;

            (ProjectFixResult result, string source) = await FixProjectAsync(0, new CodeFixerOptions(), ThrowVariable);

            Assert.Equal(ProjectFixKind.Success, result.Kind);
            Assert.DoesNotContain(ThrowVariable, source);
            Assert.Contains("AD0001", stringWriter.ToString());
        }
        finally
        {
            Logger.Out = originalOut;
        }
    }

    private static async Task VerifySuppressedVariableIsNotFixedAsync(CodeFixerOptions options)
    {
        (ProjectFixResult result, string source) = await FixProjectAsync(0, options, $"{SuppressedVariable} {UnusedVariable}");

        Assert.Equal(ProjectFixKind.Success, result.Kind);
        Assert.Single(result.FixedDiagnostics);
        Assert.Contains(SuppressedVariable, source);
        Assert.DoesNotContain(UnusedVariable, source);
    }

    private static async Task<(ProjectFixResult result, string source)> FixProjectAsync(
        int errorCount,
        CodeFixerOptions options,
        string variables = UnusedVariable,
        ReportDiagnostic generalDiagnosticOption = ReportDiagnostic.Default)
    {
        string errors = string.Concat(Enumerable.Range(1, errorCount).Select(f => $"Missing{f}(); "));

        using var workspace = new AdhocWorkspace();
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "Test",
            "Test",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, generalDiagnosticOption: generalDiagnosticOption),
            metadataReferences: CSharpTestOptions.Default.MetadataReferences));
        Document document = workspace.AddDocument(
            project.Id,
            "Test.cs",
            SourceText.From($"class C {{ void M() {{ {variables} {errors}}} }}"));

        var analyzerLoader = new AnalyzerLoader([AnalyzerAssembly.Load(typeof(CodeFixerTests).Assembly)], options);
        var codeFixer = new CodeFixer(workspace.CurrentSolution, analyzerLoader, options: options);

        TextReader originalIn = Console.In;

        try
        {
            // Debug build of CodeFixer asks whether to stop.
            Console.SetIn(new StringReader("Y"));

            ProjectFixResult result = await codeFixer.FixProjectAsync(document.Project);
            SourceText text = await workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

            return (result, text.ToString());
        }
        finally
        {
            Console.SetIn(originalIn);
        }
    }

#pragma warning disable RS1036, RS1038, RS1041, RS2008 // Rules for projects that ship analyzers
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    private sealed class UnusedVariableSuppressor : DiagnosticSuppressor
    {
        private static readonly SuppressionDescriptor _compilerDescriptor = new("TESTSPR0001", "CS0168", "Test");
        private static readonly SuppressionDescriptor _analyzerDescriptor = new("TESTSPR0002", "RCS9999", "Test");

        public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [_compilerDescriptor, _analyzerDescriptor];

        public override void ReportSuppressions(SuppressionAnalysisContext context)
        {
            foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            {
                string message = diagnostic.GetMessage();

                if (message.Contains("throwException"))
                    throw new InvalidOperationException();

                if (message.Contains("suppressed"))
                    context.ReportSuppression(Suppression.Create((diagnostic.Id == "CS0168") ? _compilerDescriptor : _analyzerDescriptor, diagnostic));
            }
        }
    }

    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    private sealed class VariableAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor _descriptor = new("RCS9999", "Test", "Variable '{0}'", "Test", DiagnosticSeverity.Warning, isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [_descriptor];

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);

            context.RegisterSyntaxNodeAction(
                f =>
                {
                    SyntaxToken identifier = ((VariableDeclaratorSyntax)f.Node).Identifier;

                    if (identifier.ValueText.StartsWith("analyzer_"))
                        f.ReportDiagnostic(Diagnostic.Create(_descriptor, identifier.GetLocation(), identifier.ValueText));
                },
                SyntaxKind.VariableDeclarator);
        }
    }
#pragma warning restore RS1036, RS1038, RS1041, RS2008

    [ExportCodeFixProvider(LanguageNames.CSharp)]
    private sealed class RemoveUnusedVariableCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds => ["CS0168", "RCS9999"];

        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);

            LocalDeclarationStatementSyntax statement = root
                .FindNode(context.Span)
                .FirstAncestorOrSelf<LocalDeclarationStatementSyntax>();

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Remove unused variable",
                    _ => Task.FromResult(context.Document.WithSyntaxRoot(root.RemoveNode(statement, SyntaxRemoveOptions.KeepNoTrivia))),
                    equivalenceKey: nameof(RemoveUnusedVariableCodeFixProvider)),
                context.Diagnostics);
        }
    }
}
