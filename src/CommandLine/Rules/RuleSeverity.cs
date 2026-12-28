// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Severity of rules that are enabled by a command. Lowercase name is a value in .editorconfig.
/// </summary>
internal enum RuleSeverity
{
    Suggestion,
    Warning,
    Error,
}
