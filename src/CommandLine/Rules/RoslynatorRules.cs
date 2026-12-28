// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Roslynator.Metadata;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Information about Roslynator analyzers that cannot be obtained from an analyzer assembly.
/// It corresponds to the version of the command-line tool, not to the version of analyzers used by a project.
/// </summary>
internal static class RoslynatorRules
{
    private static readonly Regex _idRegex = new(@"\ARCS\d{4}\z", RegexOptions.CultureInvariant);

    private static readonly Regex _idWithAnyNumberRegex = new(@"\ARCS\d+\z", RegexOptions.CultureInvariant);

    private static readonly Lazy<ImmutableDictionary<string, AnalyzerMetadata>> _analyzers = new(
        () => MetadataFile.ReadAnalyzers(LoadDocument("Analyzers.xml")).ToImmutableDictionary(f => f.Id));

    private static readonly Lazy<ImmutableDictionary<string, AnalyzerOptionMetadata>> _options = new(
        () => MetadataFile.ReadOptions(LoadDocument("ConfigOptions.xml")).ToImmutableDictionary(f => f.Key));

    public static ImmutableDictionary<string, AnalyzerMetadata> Analyzers => _analyzers.Value;

    public static ImmutableDictionary<string, AnalyzerOptionMetadata> Options => _options.Value;

    /// <summary>
    /// Options that only supplement other options, so they do not indicate that a rule should be enabled.
    /// </summary>
    public static ImmutableHashSet<string> SupplementaryOptions { get; } = ["roslynator_tab_length"];

    /// <summary>
    /// Severities that are recognized by the compiler.
    /// </summary>
    public static ImmutableArray<string> Severities { get; } = ["none", "silent", "suggestion", "warning", "error", "default"];

    /// <summary>
    /// Pairs of analyzers where one analyzer reports code that is required by the other one.
    /// </summary>
    public static ImmutableArray<(string Id1, string Id2)> Conflicts { get; } =
    [
        ("RCS0012", "RCS0036"),
        ("RCS0044", "RCS0045"),
        ("RCS1002", "RCS1007"),
        ("RCS1003", "RCS1004"),
        ("RCS1004", "RCS1007"),
        ("RCS1004", "RCS1126"),
        ("RCS1031", "RCS1111"),
    ];

    /// <summary>
    /// Rules that require specific line endings. Line endings in a working copy can be changed by Git,
    /// so it is not possible to deduce from source files which rule should be enabled.
    /// </summary>
    public static ImmutableHashSet<string> LineEndingRules { get; } = ["RCS0044", "RCS0045"];

    public static bool IsRoslynatorId(string id) => _idRegex.IsMatch(id);

    /// <summary>
    /// Determines whether the id looks like an id of a Roslynator rule, even if it has wrong number of digits.
    /// </summary>
    public static bool HasRoslynatorPrefix(string id) => _idWithAnyNumberRegex.IsMatch(id);

    public static bool IsRemoved(AnalyzerMetadata analyzer) => analyzer.Status != AnalyzerStatus.Enabled;

    public static bool IsValidSeverity(string value) => Severities.Contains(value, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Determines whether an entry has a value that is not recognized, so the entry has no effect.
    /// </summary>
    public static bool IsInvalid(ConfigEntry entry)
    {
        if (entry.RuleId is not null)
            return !IsValidSeverity(entry.Value);

        return Options.TryGetValue(entry.Key, out AnalyzerOptionMetadata option)
            && !IsValidValue(option, entry.Value);
    }

    public static bool IsValidValue(AnalyzerOptionMetadata option, string value)
    {
        if (option.Values.Count > 0)
            return option.Values.Any(f => string.Equals(f.Value, value, StringComparison.OrdinalIgnoreCase));

        return option.DefaultValuePlaceholder switch
        {
            "true|false" => bool.TryParse(value, out _),
            "<NUM>" => int.TryParse(value, out _),
            _ => true,
        };
    }

    /// <summary>
    /// Gets all values of an option, or empty array if the option is a number.
    /// </summary>
    public static ImmutableArray<string> GetValues(AnalyzerOptionMetadata option)
    {
        if (option.Values.Count > 0)
            return option.Values.Select(f => f.Value).ToImmutableArray();

        return (option.DefaultValuePlaceholder == "true|false") ? ["true", "false"] : [];
    }

    private static XDocument LoadDocument(string name)
    {
        using Stream stream = typeof(RoslynatorRules).Assembly.GetManifestResourceStream("Roslynator.CommandLine." + name);

        return XDocument.Load(stream);
    }
}
