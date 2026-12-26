// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Roslynator.CommandLine.Rules;

internal readonly record struct ConfigSection(ConfigFile File, string Name);

/// <summary>
/// Finds sections of config files that are applied to a source file.
/// </summary>
internal sealed class ConfigSectionMatcher
{
    private const string KeyPrefix = "section_";

    private readonly AnalyzerConfigSet _configSet;
    private readonly ImmutableArray<ConfigSection> _sections;
    private readonly ImmutableArray<ConfigSection> _globalSections;

    // Compiler does not expose which sections are applied to a file. Therefore, it evaluates copies of config files
    // where each section contains just one unique key. This way globs and 'root = true' are interpreted by the compiler.
    public ConfigSectionMatcher(IEnumerable<ConfigFile> files)
    {
        ImmutableArray<ConfigSection>.Builder sections = ImmutableArray.CreateBuilder<ConfigSection>();
        ImmutableArray<AnalyzerConfig>.Builder configs = ImmutableArray.CreateBuilder<AnalyzerConfig>();

        foreach (ConfigFile file in files.Where(f => !f.IsGlobal))
        {
            var sb = new StringBuilder();

            if (file.IsRoot)
                sb.Append("root = true\n");

            foreach (string name in file.Entries.Select(f => f.Section).Where(f => f.Length > 0).Distinct())
            {
                sb.Append($"[{name}]\n{KeyPrefix}{sections.Count} = true\n");
                sections.Add(new ConfigSection(file, name));
            }

            configs.Add(AnalyzerConfig.Parse(sb.ToString(), file.Path));
        }

        _configSet = AnalyzerConfigSet.Create(configs);
        _sections = sections.ToImmutable();
        _globalSections = files.Where(f => f.IsGlobal).Select(f => new ConfigSection(f, "")).ToImmutableArray();
    }

    public IEnumerable<ConfigSection> GetSections(string filePath)
    {
        return _configSet.GetOptionsForSourcePath(filePath).AnalyzerOptions.Keys
            .Where(f => f.StartsWith(KeyPrefix, StringComparison.Ordinal))
            .Select(f => _sections[int.Parse(f.Substring(KeyPrefix.Length))])
            .Concat(_globalSections);
    }
}
