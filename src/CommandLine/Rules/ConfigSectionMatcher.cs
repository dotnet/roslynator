// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Finds sections of config files that are applied to a source file.
/// </summary>
internal sealed class ConfigSectionMatcher
{
    private const string SectionKeyPrefix = "section_";
    private const string FileKeyPrefix = "file_";

    private readonly AnalyzerConfigSet _configSet;
    private readonly ImmutableArray<ConfigFile> _files;
    private readonly ImmutableArray<ConfigSection> _sections;
    private readonly ImmutableArray<ConfigSection> _globalSections;

    // Compiler does not expose which sections are applied to a file. Therefore, it evaluates copies of config files
    // where each section contains just one unique key. This way globs and 'root = true' are interpreted by the compiler.
    public ConfigSectionMatcher(IEnumerable<ConfigFile> files)
    {
        ImmutableArray<ConfigSection>.Builder sections = ImmutableArray.CreateBuilder<ConfigSection>();
        ImmutableArray<AnalyzerConfig>.Builder configs = ImmutableArray.CreateBuilder<AnalyzerConfig>();

        _files = files.Where(f => !f.IsGlobal).ToImmutableArray();

        for (int i = 0; i < _files.Length; i++)
        {
            ConfigFile file = _files[i];
            var sb = new StringBuilder();

            if (file.IsRoot)
                sb.Append("root = true\n");

            sb.Append($"[*]\n{FileKeyPrefix}{i} = true\n");

            foreach (string name in file.Entries.Select(f => f.Section).Where(f => f.Length > 0).Distinct())
            {
                sb.Append($"[{name}]\n{SectionKeyPrefix}{sections.Count} = true\n");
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
        return GetIndexes(filePath, SectionKeyPrefix)
            .Select(f => _sections[f])
            .Concat(_globalSections);
    }

    /// <summary>
    /// Gets .editorconfig files that are applied to a source file, even if none of their sections matches the file.
    /// </summary>
    public IEnumerable<ConfigFile> GetFiles(string filePath)
    {
        return GetIndexes(filePath, FileKeyPrefix).Select(f => _files[f]);
    }

    private IEnumerable<int> GetIndexes(string filePath, string keyPrefix)
    {
        return _configSet.GetOptionsForSourcePath(filePath).AnalyzerOptions.Keys
            .Where(f => f.StartsWith(keyPrefix, StringComparison.Ordinal))
            .Select(f => int.Parse(f.Substring(keyPrefix.Length)));
    }
}
