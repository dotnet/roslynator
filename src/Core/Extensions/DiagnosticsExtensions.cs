// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator;

/// <summary>
/// A set of extension methods for <see cref="SymbolAnalysisContext"/>, <see cref="SyntaxNodeAnalysisContext"/> and <see cref="SyntaxTreeAnalysisContext"/>.
/// </summary>
public static class DiagnosticsExtensions
{
    #region SymbolAnalysisContext
    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxNode node,
        params object?[]? messageArgs)
    {
        if (node is null)
            throw new ArgumentNullException(nameof(node));

        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: node.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxToken token,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: token.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxTrivia trivia,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: trivia.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            properties: properties,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="ISymbol"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SymbolAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            properties: properties,
            messageArgs: messageArgs));
    }
    #endregion SymbolAnalysisContext

    #region SyntaxNodeAnalysisContext
    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxNode node,
        params object?[]? messageArgs)
    {
        if (node is null)
            throw new ArgumentNullException(nameof(node));

        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: node.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxToken token,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: token.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxTrivia trivia,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: trivia.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            properties: properties,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxNode"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxNodeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            properties: properties,
            messageArgs: messageArgs));
    }
    #endregion SyntaxNodeAnalysisContext

    #region SyntaxTreeAnalysisContext
    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxNode node,
        params object?[]? messageArgs)
    {
        if (node is null)
            throw new ArgumentNullException(nameof(node));

        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: node.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxToken token,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: token.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        SyntaxTrivia trivia,
        params object?[]? messageArgs)
    {
        ReportDiagnostic(
            context: context,
            descriptor: descriptor,
            location: trivia.GetLocation(),
            messageArgs: messageArgs);
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            properties: properties,
            messageArgs: messageArgs));
    }

    /// <summary>
    /// Report a <see cref="Diagnostic"/> about a <see cref="SyntaxTree"/>.
    /// </summary>
    public static void ReportDiagnostic(
        this SyntaxTreeAnalysisContext context,
        DiagnosticDescriptor descriptor,
        Location? location,
        IEnumerable<Location> additionalLocations,
        ImmutableDictionary<string, string?>? properties,
        params object?[]? messageArgs)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            descriptor: descriptor,
            location: location,
            additionalLocations: additionalLocations,
            properties: properties,
            messageArgs: messageArgs));
    }
    #endregion SyntaxTreeAnalysisContext

    internal static ReportDiagnostic ToReportDiagnostic(this DiagnosticSeverity diagnosticSeverity)
    {
        switch (diagnosticSeverity)
        {
            case DiagnosticSeverity.Hidden:
                return Microsoft.CodeAnalysis.ReportDiagnostic.Hidden;
            case DiagnosticSeverity.Info:
                return Microsoft.CodeAnalysis.ReportDiagnostic.Info;
            case DiagnosticSeverity.Warning:
                return Microsoft.CodeAnalysis.ReportDiagnostic.Warn;
            case DiagnosticSeverity.Error:
                return Microsoft.CodeAnalysis.ReportDiagnostic.Error;
            default:
                throw new ArgumentException($"Unknown value '{diagnosticSeverity}'.", nameof(diagnosticSeverity));
        }
    }

    internal static DiagnosticSeverity ToDiagnosticSeverity(this ReportDiagnostic reportDiagnostic)
    {
        switch (reportDiagnostic)
        {
            case Microsoft.CodeAnalysis.ReportDiagnostic.Error:
                return DiagnosticSeverity.Error;
            case Microsoft.CodeAnalysis.ReportDiagnostic.Warn:
                return DiagnosticSeverity.Warning;
            case Microsoft.CodeAnalysis.ReportDiagnostic.Info:
                return DiagnosticSeverity.Info;
            case Microsoft.CodeAnalysis.ReportDiagnostic.Hidden:
                return DiagnosticSeverity.Hidden;
            default:
                throw new ArgumentException($"Unknown value '{reportDiagnostic}'.", nameof(reportDiagnostic));
        }
    }

    internal static bool IsAnalyzerExceptionDiagnostic(this Diagnostic diagnostic)
    {
        return IsAnalyzerExceptionDescriptor(diagnostic.Descriptor);
    }

    internal static bool IsAnalyzerExceptionDescriptor(this DiagnosticDescriptor descriptor)
    {
        if (descriptor.Id == "AD0001"
            || descriptor.Id == "AD0002")
        {
            foreach (string tag in descriptor.CustomTags)
            {
                if (tag == WellKnownDiagnosticTags.AnalyzerException)
                    return true;
            }
        }

        return false;
    }

    internal static bool IsEffective(this DiagnosticDescriptor descriptor, SymbolAnalysisContext context)
    {
        return IsEffective(
            descriptor,
            context.Symbol.Locations[0].SourceTree!,
            context.Compilation.Options,
            context.CancellationToken);
    }

    internal static bool IsEffective(this DiagnosticDescriptor descriptor, SyntaxNodeAnalysisContext context)
    {
        return IsEffective(
            descriptor,
            context.Node.SyntaxTree,
            context.Compilation.Options,
            context.CancellationToken);
    }

    internal static bool IsEffective(
        this DiagnosticDescriptor descriptor,
        SyntaxTree syntaxTree,
        CompilationOptions compilationOptions,
        CancellationToken cancellationToken = default)
    {
        SyntaxTreeOptionsProvider? provider = compilationOptions.SyntaxTreeOptionsProvider;

        if (provider?.TryGetDiagnosticValue(syntaxTree, descriptor.Id, cancellationToken, out ReportDiagnostic reportDiagnostic) != true
            && !compilationOptions.SpecificDiagnosticOptions.TryGetValue(descriptor.Id, out reportDiagnostic))
        {
            provider?.TryGetGlobalDiagnosticValue(descriptor.Id, cancellationToken, out reportDiagnostic);
        }

        return reportDiagnostic switch
        {
            Microsoft.CodeAnalysis.ReportDiagnostic.Default => descriptor.IsEnabledByDefault,
            Microsoft.CodeAnalysis.ReportDiagnostic.Suppress => false,
            _ => true,
        };
    }

    /// <summary>
    /// Returns <see langword="false"/> only if the compiler would discard the diagnostic in the analyzed syntax tree,
    /// so an analyzer can skip its work without losing any diagnostic.
    /// </summary>
    /// <remarks>
    /// Unlike <c>IsEffective</c>, this method also takes into account bulk configuration
    /// (<c>dotnet_analyzer_diagnostic.category-*.severity</c> and <c>dotnet_analyzer_diagnostic.severity</c>).
    /// It is not intended for descriptors tagged with <see cref="WellKnownDiagnosticTags.NotConfigurable"/>.
    /// </remarks>
    internal static bool CanBeReported(this DiagnosticDescriptor descriptor, SyntaxNodeAnalysisContext context)
    {
        SyntaxTree syntaxTree = context.Node.SyntaxTree;
        CompilationOptions compilationOptions = context.Compilation.Options;
        SyntaxTreeOptionsProvider? provider = compilationOptions.SyntaxTreeOptionsProvider;

        ReportDiagnostic treeValue = default;
        bool hasTreeValue = provider?.TryGetDiagnosticValue(syntaxTree, descriptor.Id, context.CancellationToken, out treeValue) == true;

        // Explicit value 'Default' (e.g. '/warnaserror-:ID') also enables a rule that is disabled by default.
        if (compilationOptions.SpecificDiagnosticOptions.TryGetValue(descriptor.Id, out ReportDiagnostic specificValue))
        {
            // Command line overrides EditorConfig since Roslyn 4.0, it was the other way around before.
            // It is therefore safe to skip the analysis only if neither of them enables the diagnostic.
            if (specificValue == Microsoft.CodeAnalysis.ReportDiagnostic.Default)
                return !hasTreeValue || treeValue != Microsoft.CodeAnalysis.ReportDiagnostic.Suppress;

            return specificValue != Microsoft.CodeAnalysis.ReportDiagnostic.Suppress
                || (hasTreeValue && treeValue != Microsoft.CodeAnalysis.ReportDiagnostic.Suppress);
        }

        if (hasTreeValue)
            return treeValue != Microsoft.CodeAnalysis.ReportDiagnostic.Suppress;

        if (provider?.TryGetGlobalDiagnosticValue(descriptor.Id, context.CancellationToken, out ReportDiagnostic globalValue) == true)
            return globalValue != Microsoft.CodeAnalysis.ReportDiagnostic.Suppress;

        // Bulk configuration does not apply to rules that are disabled by default.
        if (!descriptor.IsEnabledByDefault)
            return false;

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(syntaxTree);

        if (configOptions.TryGetValue(GetCategorySeverityKey(descriptor.Category), out string? severity)
            && IsValidSeverity(severity))
        {
            return !IsNone(severity);
        }

        return !configOptions.TryGetValue("dotnet_analyzer_diagnostic.severity", out severity)
            || !IsNone(severity);

        static string GetCategorySeverityKey(string category)
        {
            return (category == "Roslynator")
                ? "dotnet_analyzer_diagnostic.category-Roslynator.severity"
                : $"dotnet_analyzer_diagnostic.category-{category}.severity";
        }

        static bool IsNone(string value) => string.Equals(value, "none", StringComparison.OrdinalIgnoreCase);

        // The compiler ignores a category severity that is not valid and continues with the severity for all analyzers.
        static bool IsValidSeverity(string value)
        {
            return IsNone(value)
                || string.Equals(value, "default", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "silent", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "refactoring", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "suggestion", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "warning", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "error", StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static ReportDiagnostic GetEffectiveSeverity(
        this DiagnosticDescriptor descriptor,
        SyntaxTree? syntaxTree,
        CompilationOptions? compilationOptions,
        CancellationToken cancellationToken = default)
    {
        if (compilationOptions is not null)
        {
            SyntaxTreeOptionsProvider? provider = compilationOptions.SyntaxTreeOptionsProvider;

            if (syntaxTree is not null
                && provider?.TryGetDiagnosticValue(syntaxTree, descriptor.Id, cancellationToken, out ReportDiagnostic treeReportDiagnostic) == true)
            {
                return ReportDiagnosticOrDescriptorDefaultSeverity(treeReportDiagnostic, descriptor);
            }

            if (compilationOptions.SpecificDiagnosticOptions.TryGetValue(descriptor.Id, out ReportDiagnostic reportDiagnostic))
                return ReportDiagnosticOrDescriptorDefaultSeverity(reportDiagnostic, descriptor);

            if (provider?.TryGetGlobalDiagnosticValue(descriptor.Id, cancellationToken, out ReportDiagnostic globalReportDiagnostic) == true)
                return ReportDiagnosticOrDescriptorDefaultSeverity(globalReportDiagnostic, descriptor);
        }

        return (descriptor.IsEnabledByDefault)
            ? descriptor.DefaultSeverity.ToReportDiagnostic()
            : Microsoft.CodeAnalysis.ReportDiagnostic.Suppress;
    }

    internal static bool IsEffective(this DiagnosticDescriptor descriptor, Compilation compilation)
    {
        return IsEffective(descriptor, compilation.Options);
    }

    internal static bool IsEffective(this DiagnosticDescriptor descriptor, CompilationOptions compilationOptions)
    {
        return (compilationOptions.SpecificDiagnosticOptions.GetValueOrDefault(descriptor.Id)) switch
        {
            Microsoft.CodeAnalysis.ReportDiagnostic.Default => descriptor.IsEnabledByDefault,
            Microsoft.CodeAnalysis.ReportDiagnostic.Suppress => false,
            _ => true,
        };
    }

    private static ReportDiagnostic ReportDiagnosticOrDescriptorDefaultSeverity(ReportDiagnostic reportDiagnostic, DiagnosticDescriptor descriptor)
    {
        return (reportDiagnostic == Microsoft.CodeAnalysis.ReportDiagnostic.Default)
                    ? descriptor.DefaultSeverity.ToReportDiagnostic()
                    : reportDiagnostic;
    }
}
