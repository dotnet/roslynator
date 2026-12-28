// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

// Rules for analyzers that are distributed to users
#pragma warning disable RS1036, RS1038, RS1041, RS2008

namespace Roslynator.CommandLine.Tests;

/// <summary>
/// Analyzer that always fails.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FailingAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor _descriptor = new("RCS1208", "Failing", "Failing", "Roslynator", DiagnosticSeverity.Info, isEnabledByDefault: false);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [_descriptor];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSyntaxTreeAction(_ => throw new InvalidOperationException());
    }
}
