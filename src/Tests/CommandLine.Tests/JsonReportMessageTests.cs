// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Diagnostics.Telemetry;
using Newtonsoft.Json.Linq;
using Roslynator.CommandLine.Json;
using Roslynator.Diagnostics;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class JsonReportMessageTests
{
    [Theory]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public static void MessageWithArguments(string format)
    {
        Diagnostic diagnostic = Diagnostic.Create(CreateDescriptor("Remove '{0}'"), Location.None, "== true");

        Assert.Equal("Remove '== true'", GetText(format, DiagnosticInfo.Create(diagnostic)));
    }

    [Theory]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public static void MessageIsFormattedWithCulture(string format)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo("cs");

        Diagnostic diagnostic = Diagnostic.Create(CreateDescriptor("Value {0}"), Location.None, 1.5);

        Assert.Equal("Value 1,5", GetText(format, DiagnosticInfo.Create(diagnostic, culture), culture));
    }

    [Theory]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public static void CompilerError(string format)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "A",
            [CSharpSyntaxTree.ParseText("class C { int M() => missing; }", path: Path.Combine(Path.GetTempPath(), "C.cs"))],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CultureInfo culture = CultureInfo.InvariantCulture;

        Diagnostic diagnostic = compilation.GetDiagnostics().Single(f => f.Id == "CS0103");

        // Compiler errors do not have a title
        Assert.Equal("", diagnostic.Descriptor.Title.ToString(culture));

        Assert.Equal("The name 'missing' does not exist in the current context", GetText(format, DiagnosticInfo.Create(diagnostic, culture), culture));
    }

    [Theory]
    [InlineData("gitlab")]
    [InlineData("sarif")]
    public static void EmptyMessage_Title(string format)
    {
        Diagnostic diagnostic = Diagnostic.Create(CreateDescriptor(""), Location.None);

        Assert.Equal("Title", GetText(format, DiagnosticInfo.Create(diagnostic)));
    }

    private static DiagnosticDescriptor CreateDescriptor(string messageFormat)
    {
#pragma warning disable RS2008 // Enable analyzer release tracking
        return new("X0001", "Title", messageFormat, "Category", DiagnosticSeverity.Warning, isEnabledByDefault: true);
#pragma warning restore RS2008
    }

    private static string GetText(string format, DiagnosticInfo diagnostic, CultureInfo culture = null)
    {
        var result = new ProjectAnalysisResult(
            default,
            [],
            [diagnostic],
            ImmutableDictionary<DiagnosticAnalyzer, AnalyzerTelemetryInfo>.Empty);

        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            if (format == "gitlab")
            {
                DiagnosticGitLabJsonSerializer.Serialize([new AnalyzeCommandResult(CommandStatus.NotSuccess, [result], null)], path, culture);

                return (string)JArray.Parse(File.ReadAllText(path)).Single()["description"];
            }

            DiagnosticSarifJsonSerializer.Serialize([result], path, culture);

            return (string)JObject.Parse(File.ReadAllText(path))["runs"].Single()["results"].Single()["message"]["text"];
        }
        finally
        {
            File.Delete(path);
        }
    }
}
