// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator;

internal static class CompilationExtensions
{
    /// <summary>
    /// Gets compiler diagnostics that are not suppressed by any <see cref="DiagnosticSuppressor"/> contained in the specified analyzers.
    /// </summary>
    public static async Task<ImmutableArray<Diagnostic>> GetCompilerDiagnosticsAsync(
        this Compilation compilation,
        ImmutableArray<DiagnosticAnalyzer> analyzers,
        AnalyzerOptions analyzerOptions,
        bool concurrentAnalysis,
        Action<Diagnostic> onSuppressorException,
        CancellationToken cancellationToken)
    {
        ImmutableArray<DiagnosticAnalyzer> suppressors = analyzers.Where(f => f is DiagnosticSuppressor).ToImmutableArray();

        if (!suppressors.Any())
            return compilation.GetDiagnostics(cancellationToken);

        var options = new CompilationWithAnalyzersOptions(
            options: analyzerOptions,
            // Exception thrown when a suppressor is applied is passed only to this callback, it is not included in the returned diagnostics.
            onAnalyzerException: (_, _, diagnostic) => onSuppressorException(diagnostic),
            concurrentAnalysis: concurrentAnalysis,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: false);

        // Suppressors do not report diagnostics on their own, so the result contains only compiler diagnostics.
        return await new CompilationWithAnalyzers(compilation, suppressors, options).GetAllDiagnosticsAsync(cancellationToken).ConfigureAwait(false);
    }
}
