// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

internal enum RulesConfigureMode
{
    /// <summary>
    /// Enables rules that existing code complies with, except for a limited number of diagnostics.
    /// </summary>
    Suggest,

    /// <summary>
    /// Enables all rules that can be enabled.
    /// </summary>
    All,
}
