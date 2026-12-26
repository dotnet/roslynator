// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Represents .editorconfig or .globalconfig file and allows to change it without touching the rest of its content.
/// </summary>
internal sealed class ConfigFile
{
    // Same syntax as in Microsoft.CodeAnalysis.AnalyzerConfig
    private static readonly Regex _sectionRegex = new(@"^\s*\[(([^#;]|\\#|\\;)+)\]\s*([#;].*)?$", RegexOptions.CultureInvariant);
    private static readonly Regex _propertyRegex = new(@"^\s*([\w\.\-_]+)\s*[=:]\s*(.*?)\s*([#;].*)?$", RegexOptions.CultureInvariant);
    private static readonly Regex _lineRegex = new(@"[^\r\n]*(\r\n|\r|\n)|[^\r\n]+\z", RegexOptions.CultureInvariant);

    private static readonly Regex _severityKeyRegex = new(
        @"\Adotnet_diagnostic\.(?<id>[^.]+)\.severity\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // Preserves all bytes of a file that is not valid UTF-8
    private static readonly Encoding _fallbackEncoding = Encoding.GetEncoding("iso-8859-1");

    private readonly ImmutableArray<string> _lines;

    private ConfigFile(string path, ImmutableArray<string> lines, ImmutableArray<ConfigEntry> entries)
    {
        Path = path;
        _lines = lines;
        Entries = entries;
        IsRoot = HasGlobalProperty("root");

        IsGlobal = string.Equals(System.IO.Path.GetFileName(path), ".globalconfig", StringComparison.OrdinalIgnoreCase)
            || HasGlobalProperty("is_global");
    }

    public string Path { get; }

    public ImmutableArray<ConfigEntry> Entries { get; }

    /// <summary>
    /// Indicates that files in parent directories are not applied.
    /// </summary>
    public bool IsRoot { get; }

    /// <summary>
    /// Indicates that entries that are not in a section are applied to all source files.
    /// </summary>
    public bool IsGlobal { get; }

    private bool HasGlobalProperty(string key)
    {
        return Entries.Any(f => f.Section.Length == 0
            && f.Key == key
            && string.Equals(f.Value, "true", StringComparison.OrdinalIgnoreCase));
    }

    public static ConfigFile Parse(string path, string text)
    {
        ImmutableArray<string> lines = _lineRegex.Matches(text).Cast<Match>().Select(f => f.Value).ToImmutableArray();
        ImmutableArray<ConfigEntry>.Builder entries = ImmutableArray.CreateBuilder<ConfigEntry>();
        string section = "";

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r', '\n');
            string trimmed = line.TrimStart();

            if (trimmed.Length == 0
                || trimmed[0] == '#'
                || trimmed[0] == ';')
            {
                continue;
            }

            Match match = _sectionRegex.Match(line);

            if (match.Success)
            {
                section = match.Groups[1].Value;
                continue;
            }

            match = _propertyRegex.Match(line);

            if (match.Success)
            {
                string key = match.Groups[1].Value;
                Match keyMatch = _severityKeyRegex.Match(key);

                entries.Add(new ConfigEntry(
                    i,
                    section,
                    key.ToLowerInvariant(),
                    match.Groups[2].Value,
                    (keyMatch.Success) ? keyMatch.Groups["id"].Value.ToUpperInvariant() : null));
            }
        }

        return new ConfigFile(path, lines, entries.ToImmutable());
    }

    public string ApplyEdits(IEnumerable<ConfigFileEdit> edits)
    {
        var removedLines = new HashSet<int>();
        var insertions = new SortedDictionary<int, SortedSet<string>>();

        foreach (ConfigFileEdit edit in edits)
        {
            if (edit.EnabledRuleId is null)
            {
                removedLines.Add(edit.LineIndex);
            }
            else
            {
                int index = GetInsertionLine(edit);

                if (!insertions.TryGetValue(index, out SortedSet<string> ids))
                    insertions[index] = ids = new SortedSet<string>(StringComparer.Ordinal);

                ids.Add(edit.EnabledRuleId);
            }
        }

        string newLine = GetNewLine();
        var sb = new StringBuilder();

        for (int i = 0; i < _lines.Length; i++)
        {
            if (!removedLines.Contains(i))
                sb.Append(_lines[i]);

            if (insertions.TryGetValue(i, out SortedSet<string> ids))
            {
                bool endsWithNewLine = sb.Length == 0 || sb[sb.Length - 1] is '\r' or '\n';

                foreach (string id in ids)
                {
                    if (!endsWithNewLine)
                        sb.Append(newLine);

                    sb.Append($"dotnet_diagnostic.{id}.severity = suggestion");

                    if (endsWithNewLine)
                        sb.Append(newLine);
                }
            }
        }

        return sb.ToString();
    }

    // Keeps severities together and sorted by id. If there are no severities in the section, the new one is placed after the option.
    private int GetInsertionLine(ConfigFileEdit edit)
    {
        string section = Entries.First(f => f.LineIndex == edit.LineIndex).Section;

        return Entries
            .Where(f => f.Section == section
                && f.RuleId is not null
                && RoslynatorRules.IsRoslynatorId(f.RuleId)
                && string.CompareOrdinal(f.RuleId, edit.EnabledRuleId) < 0)
            .OrderBy(f => f.RuleId, StringComparer.Ordinal)
            .ThenBy(f => f.LineIndex)
            .LastOrDefault()?
            .LineIndex ?? edit.LineIndex;
    }

    private string GetNewLine()
    {
        string line = _lines.FirstOrDefault() ?? "";

        if (line.EndsWith("\r\n", StringComparison.Ordinal))
            return "\r\n";

        if (line.EndsWith("\n", StringComparison.Ordinal))
            return "\n";

        return (line.EndsWith("\r", StringComparison.Ordinal)) ? "\r" : Environment.NewLine;
    }

    public static void Update(string path, IEnumerable<ConfigFileEdit> edits)
    {
        byte[] bytes = File.ReadAllBytes(path);
        string text;
        Encoding encoding;

        using (var stream = new MemoryStream(bytes))
            encoding = EncodingHelpers.DetectEncoding(stream);

        if (encoding is not null)
        {
            int preambleLength = encoding.GetPreamble().Length;
            text = encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength);
        }
        else
        {
            try
            {
                encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                text = encoding.GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                encoding = _fallbackEncoding;
                text = encoding.GetString(bytes);
            }
        }

        File.WriteAllText(path, Parse(path, text).ApplyEdits(edits), encoding);
    }
}

/// <param name="LineIndex">Zero-based index of a line.</param>
/// <param name="Section">Text of a section header, or empty string if the entry is not in a section.</param>
/// <param name="Key">Lowercase key.</param>
/// <param name="Value">Value without a comment.</param>
/// <param name="RuleId">Id of a rule if the entry sets severity of a rule.</param>
internal sealed record ConfigEntry(int LineIndex, string Section, string Key, string Value, string RuleId);

/// <param name="FilePath">Path to a file that should be changed.</param>
/// <param name="LineIndex">Line that should be removed, or line with an option if the edit enables a rule.</param>
/// <param name="EnabledRuleId">Id of a rule that should be enabled, or <c>null</c> if the line should be removed.</param>
internal sealed record ConfigFileEdit(string FilePath, int LineIndex, string EnabledRuleId = null);
