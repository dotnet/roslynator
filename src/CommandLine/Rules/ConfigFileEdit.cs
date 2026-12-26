// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Represents a change of a config file.
/// </summary>
/// <param name="FilePath">Path to a file that should be changed.</param>
/// <param name="LineIndex">Line that should be removed, or line with an option if the edit enables a rule.</param>
/// <param name="EnabledRuleId">Id of a rule that should be enabled, or <c>null</c> if the line should be removed.</param>
internal sealed record ConfigFileEdit(string FilePath, int LineIndex, string EnabledRuleId = null);
