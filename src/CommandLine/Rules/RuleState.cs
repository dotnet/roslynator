// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Roslynator.Metadata;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Describes how a rule is configured in source files.
/// </summary>
internal sealed class RuleState
{
    public RuleState(DiagnosticDescriptor descriptor, AnalyzerMetadata metadata)
    {
        Descriptor = descriptor;
        Metadata = metadata;

        RequiredOptions = metadata?.ConfigOptions.Where(f => f.IsRequired).Select(f => f.Key).ToImmutableArray()
            ?? ImmutableArray<string>.Empty;
    }

    public DiagnosticDescriptor Descriptor { get; }

    public string Id => Descriptor.Id;

    /// <summary>
    /// Metadata, or <c>null</c> if the rule is newer than the command-line tool.
    /// </summary>
    public AnalyzerMetadata Metadata { get; }

    /// <summary>
    /// Options where at least one of them has to be set, otherwise the rule does nothing.
    /// </summary>
    public ImmutableArray<string> RequiredOptions { get; }

    /// <summary>
    /// Severity is specified for at least one source file.
    /// </summary>
    public bool IsConfigured { get; set; }

    /// <summary>
    /// Severity is not specified for at least one source file.
    /// </summary>
    public bool IsUnconfigured => UnconfiguredFiles.Count > 0;

    /// <summary>
    /// Severity is set by <c>dotnet_analyzer_diagnostic</c> for at least one source file.
    /// </summary>
    public bool HasBulkSeverity { get; set; }

    public bool IsEffective => EffectiveFiles.Count > 0;

    /// <summary>
    /// Source files where severity is not specified.
    /// </summary>
    public HashSet<string> UnconfiguredFiles { get; } = [];

    /// <summary>
    /// Source files where the rule is enabled, even if a required option is missing.
    /// </summary>
    public HashSet<string> EffectiveFiles { get; } = [];

    /// <summary>
    /// Source files where none of required options is set. It does not depend on severity of the rule.
    /// </summary>
    public HashSet<string> FilesWithoutRequiredOption { get; } = [];

    /// <summary>
    /// Projects where the rule has configured severity but none of its required options is set.
    /// </summary>
    public HashSet<string> ProjectsWithoutRequiredOption { get; } = [];

    /// <summary>
    /// Projects where the rule is only enabled by default and none of its required options is set.
    /// </summary>
    public HashSet<string> ProjectsWithUndecidedOption { get; } = [];
}
