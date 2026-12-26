// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Roslynator.Testing.CSharp;

[CollectionDefinition(nameof(LogHelpersTests), DisableParallelization = true)]
[Collection(nameof(LogHelpersTests))]
public class LogHelpersTests
{
    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(1, 1, null)]
    [InlineData(10, 10, null)]
    [InlineData(11, 10, "and 1 more error")]
    [InlineData(12, 10, "and 2 more errors")]
    [InlineData(15, 10, "and 5 more errors")]
    [InlineData(2000, 10, "and 1990 more errors")]
    public void WriteCompilerErrors_ReturnsNumberOfErrors(int errorCount, int expectedWrittenCount, string expectedMessage)
    {
        (int count, string[] lines) = WriteCompilerErrors(CreateDiagnostics("CS0103", DiagnosticSeverity.Error, errorCount));

        Assert.Equal(errorCount, count);
        Assert.Equal(expectedWrittenCount, lines.Count(f => f.Contains("CS0103")));
        Assert.Equal(expectedMessage, lines.SingleOrDefault(f => f.Contains(" more "))?.Trim());
    }

    [Fact]
    public void WriteCompilerErrors_SkipsWarningsAndIgnoredIds()
    {
        ImmutableArray<Diagnostic> diagnostics = CreateDiagnostics("CS0168", DiagnosticSeverity.Warning, 20)
            .AddRange(CreateDiagnostics("CS0246", DiagnosticSeverity.Error, 20))
            .AddRange(CreateDiagnostics("CS0103", DiagnosticSeverity.Error, 3));

        (int count, string[] lines) = WriteCompilerErrors(diagnostics, new HashSet<string>() { "CS0246" });

        Assert.Equal(3, count);
        Assert.Equal(3, lines.Length);
        Assert.All(lines, f => Assert.Contains("CS0103", f));
    }

    private static ImmutableArray<Diagnostic> CreateDiagnostics(string id, DiagnosticSeverity severity, int count)
    {
        var descriptor = new DiagnosticDescriptor(id, "Title", "Message", "Compiler", severity, isEnabledByDefault: true);

        return Enumerable.Range(0, count)
            .Select(_ => Diagnostic.Create(descriptor, Location.None))
            .ToImmutableArray();
    }

    private static (int count, string[] lines) WriteCompilerErrors(
        ImmutableArray<Diagnostic> diagnostics,
        HashSet<string> ignoredCompilerDiagnosticIds = null)
    {
        TextWriterWithVerbosity originalOut = Logger.Out;
        using var stringWriter = new StringWriter();
        using var writer = new TextWriterWithVerbosity(stringWriter) { Verbosity = Verbosity.Normal };

        try
        {
            Logger.Out = writer;

            int count = LogHelpers.WriteCompilerErrors(
                diagnostics,
                ignoredCompilerDiagnosticIds: ignoredCompilerDiagnosticIds,
                indentation: "    ");

            return (count, stringWriter.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        }
        finally
        {
            Logger.Out = originalOut;
        }
    }
}
