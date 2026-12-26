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
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using Xunit;

namespace Roslynator.Testing.CSharp;

[CollectionDefinition(nameof(CodeFixerTests), DisableParallelization = true)]
[Collection(nameof(CodeFixerTests))]
public class CodeFixerTests
{
    private const string UnusedVariable = "int unused;";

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

    private static async Task<(ProjectFixResult result, string source)> FixProjectAsync(int errorCount, CodeFixerOptions options)
    {
        string errors = string.Concat(Enumerable.Range(1, errorCount).Select(f => $"Missing{f}(); "));

        using var workspace = new AdhocWorkspace();
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "Test",
            "Test",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: CSharpTestOptions.Default.MetadataReferences));
        Document document = workspace.AddDocument(
            project.Id,
            "Test.cs",
            SourceText.From($"class C {{ void M() {{ {UnusedVariable} {errors}}} }}"));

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

    [ExportCodeFixProvider(LanguageNames.CSharp)]
    private sealed class RemoveUnusedVariableCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds => ["CS0168"];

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
