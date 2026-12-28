// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Represents a place in source code that is reported by a rule.
/// </summary>
internal readonly record struct Finding(string FilePath, int Position);
