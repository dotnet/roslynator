// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Represents a change of a config file. Use one of the static methods to create it.
/// </summary>
internal sealed record ConfigFileEdit
{
    private const string SeverityKeyPrefix = "dotnet_diagnostic.";
    private const string SeverityKeySuffix = ".severity";

    private ConfigFileEdit(string filePath)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }

    /// <summary>
    /// Zero-based index of a line that is removed or changed, or <c>null</c> if an entry is added.
    /// </summary>
    public int? LineIndex { get; private init; }

    /// <summary>
    /// Section to which an entry is added. The section is created if it does not exist.
    /// </summary>
    public string Section { get; private init; }

    /// <summary>
    /// Key of an entry that is added.
    /// </summary>
    public string Key { get; private init; }

    /// <summary>
    /// Value of an entry that is added or changed, or <c>null</c> if the line is removed.
    /// </summary>
    public string Value { get; private init; }

    /// <summary>
    /// Id of a rule that is enabled by the edit.
    /// </summary>
    public string EnabledRuleId => (Value != "none") ? RuleId : null;

    /// <summary>
    /// Id of a rule whose severity is added.
    /// </summary>
    public string RuleId
    {
        get
        {
            return (Key?.StartsWith(SeverityKeyPrefix, StringComparison.Ordinal) == true)
                ? Key.Substring(SeverityKeyPrefix.Length, Key.Length - SeverityKeyPrefix.Length - SeverityKeySuffix.Length)
                : null;
        }
    }

    public static ConfigFileEdit RemoveLine(string filePath, int lineIndex)
    {
        return new(filePath) { LineIndex = lineIndex };
    }

    /// <summary>
    /// Changes a value and keeps the rest of the line.
    /// </summary>
    public static ConfigFileEdit SetValue(string filePath, int lineIndex, string value)
    {
        return new(filePath) { LineIndex = lineIndex, Value = value };
    }

    public static ConfigFileEdit AddEntry(string filePath, string section, string key, string value)
    {
        return new(filePath) { Section = section, Key = key, Value = value };
    }

    public static ConfigFileEdit AddSeverity(string filePath, string section, string ruleId, string severity)
    {
        return AddEntry(filePath, section, SeverityKeyPrefix + ruleId + SeverityKeySuffix, severity);
    }
}
