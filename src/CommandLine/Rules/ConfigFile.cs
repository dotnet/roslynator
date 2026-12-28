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

    // Name and index of a line for each section header
    private readonly ImmutableArray<(string Name, int LineIndex)> _headers;

    private ConfigFile(string path, ImmutableArray<string> lines, ImmutableArray<(string Name, int LineIndex)> headers, ImmutableArray<ConfigEntry> entries)
    {
        Path = path;
        _lines = lines;
        _headers = headers;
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

    /// <summary>
    /// Determines whether the entry is ignored because it is not in a section.
    /// </summary>
    public bool IsOutsideSection(ConfigEntry entry) => entry.Section.Length == 0 && !IsGlobal;

    public static ConfigFile Parse(string path, string text)
    {
        ImmutableArray<string> lines = _lineRegex.Matches(text).Cast<Match>().Select(f => f.Value).ToImmutableArray();
        ImmutableArray<ConfigEntry>.Builder entries = ImmutableArray.CreateBuilder<ConfigEntry>();
        ImmutableArray<(string, int)>.Builder headers = ImmutableArray.CreateBuilder<(string, int)>();
        var section = "";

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
                headers.Add((section, i));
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

        return new ConfigFile(path, lines, headers.ToImmutable(), entries.ToImmutable());
    }

    public string ApplyEdits(IEnumerable<ConfigFileEdit> edits)
    {
        string newLine = GetNewLine();
        var changedLines = new Dictionary<int, string>();
        var insertions = new Dictionary<int, List<ConfigFileEdit>>();
        var newSections = new List<string>();

        foreach (ConfigFileEdit edit in edits.Distinct())
        {
            if (edit.LineIndex is not null)
            {
                int lineIndex = edit.LineIndex.Value;

                if (edit.Value is null)
                {
                    changedLines[lineIndex] = "";
                }
                else if (!changedLines.ContainsKey(lineIndex))
                {
                    changedLines[lineIndex] = ReplaceValue(_lines[lineIndex], edit.Value);
                }
            }
            else if (edit.Section.Length > 0
                && !_headers.Any(f => f.Name == edit.Section))
            {
                if (!newSections.Contains(edit.Section))
                    newSections.Add(edit.Section);
            }
            else
            {
                int index = GetInsertionLine(edit);

                if (!insertions.TryGetValue(index, out List<ConfigFileEdit> entries))
                {
                    entries = new List<ConfigFileEdit>();
                    insertions[index] = entries;
                }

                entries.Add(edit);
            }
        }

        int newSectionIndex = GetNewSectionLine();
        var sb = new StringBuilder();

        for (int i = -1; i < _lines.Length; i++)
        {
            if (i >= 0)
                sb.Append((changedLines.TryGetValue(i, out string changedLine)) ? changedLine : _lines[i]);

            if (insertions.TryGetValue(i, out List<ConfigFileEdit> entries))
            {
                bool endsWithNewLine = EndsWithNewLine(sb);

                foreach (string entry in GetSortedEntries(entries))
                {
                    if (!endsWithNewLine)
                        sb.Append(newLine);

                    sb.Append(entry);

                    if (endsWithNewLine)
                        sb.Append(newLine);
                }
            }

            if (i == newSectionIndex)
            {
                foreach (string section in newSections)
                    AppendSection(section);
            }
        }

        return sb.ToString();

        void AppendSection(string section)
        {
            bool isLast = newSectionIndex == _lines.Length - 1;

            if (isLast
                && sb.Length > 0)
            {
                if (!EndsWithNewLine(sb))
                    sb.Append(newLine);

                sb.Append(newLine);
            }

            sb.Append($"[{section}]").Append(newLine);

            foreach (string entry in GetSortedEntries(edits.Where(f => f.Section == section).Distinct()))
                sb.Append(entry).Append(newLine);

            if (!isLast)
                sb.Append(newLine);
        }
    }

    private static bool EndsWithNewLine(StringBuilder sb)
    {
        return sb.Length == 0 || sb[sb.Length - 1] is '\r' or '\n';
    }

    // Options are placed before severities
    private static IEnumerable<string> GetSortedEntries(IEnumerable<ConfigFileEdit> edits)
    {
        return edits
            .OrderBy(f => f.RuleId is not null)
            .ThenBy(f => f.Key, StringComparer.Ordinal)
            .Select(f => $"{f.Key} = {f.Value}");
    }

    private static string ReplaceValue(string line, string value)
    {
        Group group = _propertyRegex.Match(line.TrimEnd('\r', '\n')).Groups[2];

        return line.Remove(group.Index, group.Length).Insert(group.Index, value);
    }

    // Returns index of a line after which the entry is placed. Severities are kept together and sorted by id, the same applies to options.
    private int GetInsertionLine(ConfigFileEdit edit)
    {
        List<ConfigEntry> entries = Entries.Where(f => f.Section == edit.Section).ToList();

        if (entries.Count == 0)
            return (edit.Section.Length > 0) ? _headers.Last(f => f.Name == edit.Section).LineIndex : -1;

        List<ConfigEntry> severities = entries.Where(f => f.RuleId is not null && RoslynatorRules.IsRoslynatorId(f.RuleId)).ToList();
        List<ConfigEntry> siblings = severities;
        string key = edit.Key.ToLowerInvariant();

        if (edit.RuleId is null)
            siblings = entries.Where(f => f.Key.StartsWith("roslynator_", StringComparison.Ordinal)).ToList();

        ConfigEntry previousEntry = siblings
            .Where(f => string.CompareOrdinal(f.Key, key) < 0)
            .OrderBy(f => f.Key, StringComparer.Ordinal)
            .ThenBy(f => f.LineIndex)
            .LastOrDefault();

        if (previousEntry is not null)
            return previousEntry.LineIndex;

        ConfigEntry nextEntry = siblings.FirstOrDefault() ?? severities.FirstOrDefault();

        return (nextEntry is not null)
            ? GetLineBeforeComments(nextEntry.LineIndex)
            : entries[entries.Count - 1].LineIndex;
    }

    // The last matching section wins, so a new section is placed before the existing ones that configure analyzers. It must not override them.
    private int GetNewSectionLine()
    {
        foreach ((string name, int lineIndex) in _headers)
        {
            if (Entries.Any(f => f.Section == name
                && (f.Key.StartsWith("roslynator_", StringComparison.Ordinal) || f.Key.StartsWith("dotnet_", StringComparison.Ordinal))))
            {
                return GetLineBeforeComments(lineIndex);
            }
        }

        return _lines.Length - 1;
    }

    // Comments above a line belong to it
    private int GetLineBeforeComments(int lineIndex)
    {
        int index = lineIndex - 1;

        while (index >= 0
            && _lines[index].TrimStart().FirstOrDefault() is '#' or ';')
        {
            index--;
        }

        return index;
    }

    private string GetNewLine()
    {
        string line = _lines.FirstOrDefault() ?? "";

        if (line.EndsWith("\r\n", StringComparison.Ordinal))
            return "\r\n";

        return line.LastOrDefault() switch
        {
            '\n' => "\n",
            '\r' => "\r",
            _ => Environment.NewLine,
        };
    }

    /// <summary>
    /// Applies edits to a file on a disk.
    /// </summary>
    /// <param name="path">Path to the file.</param>
    /// <param name="edits">Edits to apply.</param>
    /// <param name="original">Content the edits are based on, or <c>null</c> if the file did not exist.</param>
    public static void Update(string path, IEnumerable<ConfigFileEdit> edits, ConfigFile original)
    {
        try
        {
            ConfigFile file = ReadUnchanged(path, original, out Encoding encoding);

            if (file is null)
            {
                File.WriteAllText(path, Parse(path, "").ApplyEdits(edits));
            }
            else
            {
                File.WriteAllText(path, file.ApplyEdits(edits), encoding);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new UserErrorException($"Cannot update file '{path}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Throws an exception if a file on a disk differs from the content that was used to create edits.
    /// </summary>
    public static void VerifyNotChanged(string path, ConfigFile original)
    {
        try
        {
            ReadUnchanged(path, original, out _);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new UserErrorException($"Cannot read file '{path}': {ex.Message}", ex);
        }
    }

    // Edits refer to lines of the original file and they were verified against its content.
    private static ConfigFile ReadUnchanged(string path, ConfigFile original, out Encoding encoding)
    {
        encoding = null;
        ConfigFile file = (File.Exists(path)) ? Parse(path, ReadText(path, out encoding)) : null;

        if ((file is null) != (original is null)
            || file?.HasSameContent(original) == false)
        {
            throw new UserErrorException($"File '{path}' was changed while the command was running so it was not updated. Run the command again.");
        }

        return file;
    }

    // Other than ASCII characters are ignored because the original file could be decoded with a different encoding.
    private bool HasSameContent(ConfigFile other)
    {
        return _lines.Select(f => GetAscii(f)).SequenceEqual(other._lines.Select(f => GetAscii(f)));

        static string GetAscii(string line) => string.Concat(line.Where(f => f <= '\u007F'));
    }

    private static string ReadText(string path, out Encoding encoding)
    {
        byte[] bytes = File.ReadAllBytes(path);

        using (var stream = new MemoryStream(bytes))
            encoding = EncodingHelpers.DetectEncoding(stream);

        if (encoding is not null)
        {
            int preambleLength = encoding.GetPreamble().Length;
            return encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength);
        }

        try
        {
            encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return encoding.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            encoding = _fallbackEncoding;
            return encoding.GetString(bytes);
        }
    }
}
