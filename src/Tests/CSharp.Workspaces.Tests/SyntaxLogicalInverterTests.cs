// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Roslynator.CSharp.Workspaces.Tests;

public class SyntaxLogicallyInvertTests
{
    private readonly SyntaxLogicalInverter _inverter;

    public SyntaxLogicallyInvertTests()
    {
        _inverter = SyntaxLogicalInverter.Default;
    }

    [Theory]
    [InlineData("x", "!x")]
    [InlineData("!x", "x")]
    [InlineData(@"x is ""abc""", @"x is not ""abc""")]
    [InlineData("x is 1", "x is not 1")]
    [InlineData("x is null", "x is not null")]
    [InlineData("x is true", "x is false")]
    [InlineData("true", "false")]
    [InlineData("false", "true")]
    [InlineData("x >= 3", "x < 3")]
    [InlineData("x > 3", "x <= 3")]
    [InlineData("x <= 3", "x > 3")]
    [InlineData("x < 3", "x >= 3")]
    [InlineData("x == y", "x != y")]
    [InlineData("x != y", "x == y")]
    [InlineData("(bool)x || (bool)y", "!((bool)x) && !((bool)y)")]
    [InlineData("(bool)x && (bool)y", "!((bool)x) || !((bool)y)")]
    [InlineData("x ?? true", "x == false")]
    [InlineData("x ?? false", "x != true")]
    [InlineData("(bool)x ? y : z", "(bool)x ? !y : !z")]
    [InlineData("x[0]", "!x[0]")]
    [InlineData("default(bool)", "!default(bool)")]
    [InlineData("checked(x + y)", "!checked(x + y)")]
    [InlineData("unchecked(x + y)", "!unchecked(x + y)")]
    [InlineData("(bool)x", "!((bool)x)")]
    [InlineData("x & y", "!x | !y")]
    [InlineData("x ^ y", "!(x ^ y)")]
    [InlineData("x | y", "!x & !y")]
    [InlineData("x = y", "!(x = y)")]
    [InlineData("await x", "!(await x)")]
    [InlineData("x ?? y", "!(x ?? y)")]
    [InlineData("x.a", "!x.a")]
    [InlineData("x.a()", "!x.a()")]
    [InlineData("x?.a", "!x?.a")]
    public async Task LogicallyInvert(string source, string expected)
    {
        string sourceCode = $"class C {{ void M(dynamic x, dynamic y, dynamic z){{ if({source})return;}} }}";
        var workspace = new AdhocWorkspace();
        Project newProject = workspace.AddProject("TestProject", LanguageNames.CSharp);
        Document newDocument = workspace.AddDocument(newProject.Id, "TestDocument.cs", SourceText.From(sourceCode));
        SyntaxTree syntaxTree = await newDocument.GetSyntaxTreeAsync();
        Compilation compilation = await newDocument.Project.GetCompilationAsync();
        SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree);

        ExpressionSyntax expression = syntaxTree.GetRoot().DescendantNodes().OfType<IfStatementSyntax>().Single().Condition;

        ExpressionSyntax result = _inverter.LogicallyInvert(expression, semanticModel, CancellationToken.None);
        Assert.Equal(expected, result.NormalizeWhitespace().ToFullString());
    }

    [Theory]
    [InlineData("double", "x > y", "!(x > y)")]
    [InlineData("double", "x >= y", "!(x >= y)")]
    [InlineData("double", "x < y", "!(x < y)")]
    [InlineData("double", "x <= y", "!(x <= y)")]
    [InlineData("double", "x > 1", "!(x > 1)")]
    [InlineData("double", "1 > x", "!(1 > x)")]
    [InlineData("double", "x == y", "x != y")]
    [InlineData("double", "x != y", "x == y")]
    [InlineData("double", "x > 1 && y > 1", "!(x > 1) || !(y > 1)")]
    [InlineData("float", "x > y", "!(x > y)")]
    [InlineData("System.Half", "x > y", "!(x > y)")]
    [InlineData("double?", "x > y", "!(x > y)")]
    [InlineData("double?", "x > 1", "!(x > 1)")]
    [InlineData("int", "x > 1.5", "!(x > 1.5)")]
    [InlineData("int", "x > y", "x <= y")]
    [InlineData("int?", "x > 1", "x == null || x <= 1")]
    [InlineData("decimal", "x > y", "x <= y")]
    [InlineData("System.DateTime", "x > y", "x <= y")]
    public async Task LogicallyInvert_Comparison(string type, string source, string expected)
    {
        string sourceCode = $"class C {{ void M({type} x, {type} y){{ if({source})return;}} }}";
        var workspace = new AdhocWorkspace();
        Project newProject = workspace.AddProject("TestProject", LanguageNames.CSharp)
            .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
        Document newDocument = newProject.AddDocument("TestDocument.cs", SourceText.From(sourceCode));
        SyntaxTree syntaxTree = await newDocument.GetSyntaxTreeAsync();
        SemanticModel semanticModel = await newDocument.GetSemanticModelAsync();

        Assert.Empty(semanticModel.GetDiagnostics());

        ExpressionSyntax expression = syntaxTree.GetRoot().DescendantNodes().OfType<IfStatementSyntax>().Single().Condition;

        ExpressionSyntax result = _inverter.LogicallyInvert(expression, semanticModel, CancellationToken.None);
        Assert.Equal(expected, result.NormalizeWhitespace().ToFullString());
    }
}
