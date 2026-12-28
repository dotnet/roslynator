// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Represents a line with a key and a value.
/// </summary>
/// <param name="LineIndex">Zero-based index of a line.</param>
/// <param name="Section">Text of a section header, or empty string if the entry is not in a section.</param>
/// <param name="Key">Lowercase key.</param>
/// <param name="Value">Value without a comment.</param>
/// <param name="RuleId">Id of a rule if the entry sets severity of a rule.</param>
internal sealed record ConfigEntry(int LineIndex, string Section, string Key, string Value, string RuleId);
