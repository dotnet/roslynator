// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Formatting.CodeFixes.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

public class CodeActionFactoryTests
{
    // https://github.com/dotnet/roslynator/issues/1877
    [Fact]
    public async Task RegisterCodeFixesAsync_IncompleteStatement_RegistersNoFixInsteadOfThrowing()
    {
        const string source = "class C { void M(object original) { var clone.ToString(); } }";

        using var workspace = new AdhocWorkspace();

        Project project = workspace
            .AddProject("Test", LanguageNames.CSharp)
            .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));

        Document document = project.AddDocument("Test.cs", source);

        SyntaxTree tree = await document.GetSyntaxTreeAsync();
        int position = source.IndexOf("clone", StringComparison.Ordinal) + "clone".Length;

        Diagnostic diagnostic = Diagnostic.Create(
            DiagnosticRules.PutStatementOnItsOwnLine,
            Location.Create(tree, new TextSpan(position, 0)));

        var actions = new List<CodeAction>();

        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new StatementCodeFixProvider().RegisterCodeFixesAsync(context);

        Assert.Empty(actions);
    }
}
