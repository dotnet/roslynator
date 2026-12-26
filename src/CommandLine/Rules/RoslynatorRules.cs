// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Information about Roslynator analyzers that cannot be obtained from an analyzer assembly.
/// It corresponds to the version of the command-line tool, not to the version of analyzers used by a project.
/// </summary>
internal static class RoslynatorRules
{
    private static readonly Regex _idRegex = new(@"\ARCS\d{4}\z", RegexOptions.CultureInvariant);

    private static readonly Lazy<ImmutableDictionary<string, RuleMetadata>> _metadata = new(() => LoadMetadata());

    private static readonly Lazy<ImmutableDictionary<string, OptionMetadata>> _options = new(() => LoadOptions());

    public static ImmutableDictionary<string, RuleMetadata> Metadata => _metadata.Value;

    public static ImmutableDictionary<string, OptionMetadata> Options => _options.Value;

    /// <summary>
    /// Options that only supplement other options, so they do not indicate that a rule should be enabled.
    /// </summary>
    public static ImmutableHashSet<string> SupplementaryOptions { get; } = ["roslynator_tab_length"];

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

    public static bool IsRoslynatorId(string id) => _idRegex.IsMatch(id);

    private static ImmutableDictionary<string, RuleMetadata> LoadMetadata()
    {
        return LoadDocument("Analyzers.xml").Root.Elements("Analyzer")
            .Select(element => new RuleMetadata(
                element.Element("Id").Value,
                element.Element("Status")?.Value is "Obsolete" or "Disabled",
                element.Element("ObsoleteMessage")?.Value,
                element.Element("ConfigOptions")?
                    .Elements("Option")
                    .Select(f => new RuleOption("roslynator_" + f.Attribute("Key").Value, (bool?)f.Attribute("IsRequired") ?? false))
                    .ToImmutableArray()
                    ?? ImmutableArray<RuleOption>.Empty))
            .ToImmutableDictionary(f => f.Id);
    }

    private static ImmutableDictionary<string, OptionMetadata> LoadOptions()
    {
        return LoadDocument("ConfigOptions.xml").Root.Elements("Option")
            .Select(element =>
            {
                string key = element.Element("Key")?.Value
                    ?? Regex.Replace(element.Attribute("Id").Value, @"(?<=\p{Ll})(?=\p{Lu})", "_").ToLowerInvariant();

                ImmutableArray<string> values = element.Element("Values")?.Elements("Value").Select(f => f.Value).ToImmutableArray()
                    ?? ((element.Element("ValuePlaceholder")?.Value == "true|false") ? ["true", "false"] : []);

                return new OptionMetadata("roslynator_" + key, values);
            })
            .ToImmutableDictionary(f => f.Key);
    }

    private static XDocument LoadDocument(string name)
    {
        using Stream stream = typeof(RoslynatorRules).Assembly.GetManifestResourceStream("Roslynator.CommandLine." + name);

        return XDocument.Load(stream);
    }
}
