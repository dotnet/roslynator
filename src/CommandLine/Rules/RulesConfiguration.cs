// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Metadata;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Collects configuration of rules that is applied to source files. Source code is not analyzed.
/// </summary>
internal sealed class RulesConfiguration
{
    private static readonly StringComparison _pathComparison = (FileSystemHelpers.IsCaseSensitive)
        ? StringComparison.Ordinal
        : StringComparison.OrdinalIgnoreCase;

    private static readonly StringComparer _pathComparer = (FileSystemHelpers.IsCaseSensitive)
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;

    // Section for all files or for all C# files, for example [*.{cs,vb}]
    private static readonly Regex _commonSectionRegex = new(@"^\*{1,2}(\.(cs|\{([^{}]+,)?\s*cs\s*(,[^{}]+)?\}))?$");

    private readonly string _repositoryDirectoryPath;
    private readonly FileSystemFilter _fileSystemFilter;
    private readonly Dictionary<string, RuleState> _rules = [];
    private readonly Dictionary<string, ConfigFile> _files = [];
    private readonly Dictionary<string, ConfigFile> _parsedFiles = [];
    private readonly HashSet<string> _sourceFiles = [];
    private readonly Dictionary<ConfigFile, HashSet<string>> _filesByConfigFile = [];
    private readonly Dictionary<ConfigSection, HashSet<string>> _filesBySection = [];
    private readonly Dictionary<(string Id1, string Id2), RuleConflict> _conflicts = [];
    private readonly Dictionary<string, Dictionary<ConfigSection, HashSet<string>>> _ineffectiveOptions = [];

    private readonly HashSet<string> _projects = new(_pathComparer);
    private readonly HashSet<string> _incompleteProjects = new(_pathComparer);
    private readonly Dictionary<string, ImmutableArray<string>> _otherProjects = [];
    private readonly List<Project> _loadedProjects = [];

    /// <summary>
    /// Initializes a new instance of <see cref="RulesConfiguration"/>.
    /// </summary>
    /// <param name="rootDirectoryPath">Path to a directory of a project or solution.</param>
    /// <param name="fileSystemFilter">Filter of source files.</param>
    public RulesConfiguration(string rootDirectoryPath, FileSystemFilter fileSystemFilter = null)
    {
        _repositoryDirectoryPath = FindRepositoryDirectory(rootDirectoryPath) ?? rootDirectoryPath;
        _fileSystemFilter = fileSystemFilter;
    }

    public IReadOnlyCollection<RuleState> Rules => _rules.Values;

    /// <summary>
    /// Config files that are used by the projects. It does not contain files that are not applied because of 'root = true' in a nested file.
    /// </summary>
    public IReadOnlyCollection<ConfigFile> Files => _files.Values;

    /// <summary>
    /// Projects that contain rules. Project with multiple target frameworks is included multiple times.
    /// </summary>
    public IReadOnlyList<Project> Projects => _loadedProjects;

    public IReadOnlyCollection<string> SourceFiles => _sourceFiles;

    public IReadOnlyDictionary<(string Id1, string Id2), RuleConflict> Conflicts => _conflicts;

    /// <summary>
    /// Source files where an option is set and no rule that uses the option is enabled or configured.
    /// </summary>
    public IReadOnlyDictionary<string, Dictionary<ConfigSection, HashSet<string>>> IneffectiveOptions => _ineffectiveOptions;

    /// <summary>
    /// Rules that are newer than the command-line tool, so it is not known whether they require an option.
    /// </summary>
    public IEnumerable<string> UnknownRules
    {
        get
        {
            return _rules.Values
                .Where(f => f.Metadata is null)
                .Select(f => f.Id)
                .OrderBy(f => f, StringComparer.Ordinal);
        }
    }

    public RuleState GetRule(string id) => _rules[id];

    public bool TryGetRule(string id, out RuleState rule) => _rules.TryGetValue(id, out rule);

    /// <summary>
    /// Gets id of a rule whose severity is added or changed by an edit, or <c>null</c> if the edit is not related to severity.
    /// </summary>
    public string GetRuleId(ConfigFileEdit edit)
    {
        return (edit.LineIndex is not null)
            ? _files[edit.FilePath].Entries.FirstOrDefault(f => f.LineIndex == edit.LineIndex)?.RuleId
            : edit.RuleId;
    }

    /// <summary>
    /// Gets loaded config file, or <c>null</c> if the file is not used by the projects.
    /// </summary>
    public ConfigFile FindConfigFile(string path)
    {
        return _files.Values.FirstOrDefault(f => string.Equals(f.Path, path, _pathComparison));
    }

    public string GetTitle(string id) => _rules[id].Descriptor.Title.ToString();

    public bool IsSourceFile(string path) => _sourceFiles.Contains(path);

    public bool IsInRepository(string path) => IsSameOrSubdirectory(_repositoryDirectoryPath, Path.GetDirectoryName(path));

    /// <summary>
    /// Gets paths to projects that can use a config file and that were not added or not restored, for example projects from another solution.
    /// </summary>
    public ImmutableArray<string> GetOtherProjects(string configFilePath)
    {
        if (!_otherProjects.TryGetValue(configFilePath, out ImmutableArray<string> paths))
        {
            paths = ProjectFinder.FindProjects(configFilePath)
                .Where(f => !_projects.Contains(f) || _incompleteProjects.Contains(f))
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToImmutableArray();

            _otherProjects.Add(configFilePath, paths);
        }

        return paths;
    }

    /// <summary>
    /// Gets text with paths of config files that contain severity of a rule, or <c>null</c> if there is no such file.
    /// </summary>
    public string GetConfiguredFiles(string id)
    {
        List<string> paths = _files.Values
            .Where(f => f.Entries.Any(entry => entry.RuleId == id && !f.IsOutsideSection(entry)))
            .Select(f => GetDisplayPath(f.Path))
            .ToList();

        return (paths.Count > 0) ? Join(paths) : null;
    }

    /// <summary>
    /// Determines whether severity or a required option of a rule has a value that is not recognized. It could override a new entry.
    /// </summary>
    public bool HasInvalidEntry(RuleState rule)
    {
        return _files.Values.Any(file => file.Entries.Any(f => (f.RuleId == rule.Id || rule.RequiredOptions.Contains(f.Key))
            && !file.IsOutsideSection(f)
            && RoslynatorRules.IsInvalid(f)));
    }

    /// <summary>
    /// Joins values and omits the ones that exceed the limit.
    /// </summary>
    public static string Join(IReadOnlyCollection<string> values)
    {
        const int maxCount = 3;

        string text = string.Join(", ", values.OrderBy(f => f, StringComparer.Ordinal).Take(maxCount));

        return (values.Count > maxCount)
            ? $"{text} and {values.Count - maxCount} more"
            : text;
    }

    /// <summary>
    /// Finds all .editorconfig files in the repository that are applied to all source files.
    /// </summary>
    public ImmutableArray<string> FindCommonConfigFiles()
    {
        return _filesByConfigFile.Keys
            .Where(f => IsCommonConfigFile(f) && IsInRepository(f.Path))
            .Select(f => f.Path)
            .OrderBy(f => f.Length)
            .ToImmutableArray();
    }

    /// <summary>
    /// Determines whether .editorconfig is applied to all source files.
    /// </summary>
    public bool IsCommonConfigFile(ConfigFile file)
    {
        return _filesByConfigFile.TryGetValue(file, out HashSet<string> sourceFiles)
            && sourceFiles.Count == _sourceFiles.Count;
    }

    /// <summary>
    /// Gets a section for entries that should be applied to all C# files.
    /// </summary>
    public string GetCommonSection(string configFilePath)
    {
        const string defaultName = "*.cs";

        List<ConfigSection> sections = _filesBySection
            .Where(f => string.Equals(f.Key.File.Path, configFilePath, _pathComparison)
                && f.Value.Count == _sourceFiles.Count
                && _commonSectionRegex.IsMatch(f.Key.Name))
            .Select(f => f.Key)
            .OrderBy(f => f.File.Entries.First(entry => entry.Section == f.Name).LineIndex)
            .ToList();

        // The last matching section wins.
        ConfigSection section = sections.LastOrDefault(f => f.File.Entries.Any(entry => entry.Section == f.Name
            && entry.RuleId is not null
            && RoslynatorRules.IsRoslynatorId(entry.RuleId)));

        if (section.File is null)
            section = sections.LastOrDefault(f => f.Name != "*");

        return section.Name ?? defaultName;
    }

    /// <summary>
    /// Gets sections with severity of a rule that are applied to specified source files.
    /// </summary>
    public Dictionary<ConfigSection, HashSet<string>> GetSeveritySections(string id, IEnumerable<string> sourceFiles)
    {
        var sections = new Dictionary<ConfigSection, HashSet<string>>();

        foreach (KeyValuePair<ConfigSection, HashSet<string>> kvp in _filesBySection)
        {
            if (kvp.Key.File.Entries.Any(f => f.Section == kvp.Key.Name && f.RuleId == id))
            {
                var files = new HashSet<string>(kvp.Value);
                files.IntersectWith(sourceFiles);

                if (files.Count > 0)
                    sections.Add(kvp.Key, files);
            }
        }

        return sections;
    }

    /// <summary>
    /// Selects as few sections as possible, starting with the one that is applied to most of the files.
    /// </summary>
    public static IEnumerable<ConfigSection> GetCoveringSections(IEnumerable<KeyValuePair<ConfigSection, HashSet<string>>> sections)
    {
        var coveredPaths = new HashSet<string>();

        foreach (KeyValuePair<ConfigSection, HashSet<string>> section in sections
            .OrderByDescending(f => f.Value.Count)
            .ThenBy(f => f.Key.File.Path.Length)
            .ThenBy(f => f.Key.File.Path, StringComparer.Ordinal))
        {
            int count = coveredPaths.Count;
            coveredPaths.UnionWith(section.Value);

            if (coveredPaths.Count > count)
                yield return section.Key;
        }
    }

    /// <summary>
    /// Adds configuration of a project.
    /// </summary>
    /// <param name="project">Project whose configuration is added.</param>
    /// <param name="descriptors">Rules that are available in the project.</param>
    /// <param name="isComplete">Indicates that the project is loaded and restored, so all its analyzers are known.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task AddProjectAsync(
        Project project,
        IEnumerable<DiagnosticDescriptor> descriptors,
        bool isComplete = true,
        CancellationToken cancellationToken = default)
    {
        // Project with multiple target frameworks is added multiple times.
        ((isComplete) ? _projects : _incompleteProjects).Add(project.FilePath);

        ImmutableArray<RuleState> projectRules = descriptors
            .Where(f => RoslynatorRules.IsRoslynatorId(f.Id))
            .GroupBy(f => f.Id)
            .Select(f => GetOrAddRule(f.First()))
            .ToImmutableArray();

        if (projectRules.IsEmpty)
            return;

        _loadedProjects.Add(project);

        string projectDirectoryPath = Path.GetDirectoryName(project.FilePath);
        var projectFiles = new List<ConfigFile>();

        foreach (AnalyzerConfigDocument document in project.AnalyzerConfigDocuments)
        {
            if (!IsUserConfigFile(document.FilePath, projectDirectoryPath))
                continue;

            if (!_parsedFiles.TryGetValue(document.FilePath, out ConfigFile file))
            {
                SourceText text = await document.GetTextAsync(cancellationToken);

                file = ConfigFile.Parse(document.FilePath, text.ToString());
                _parsedFiles.Add(document.FilePath, file);
            }

            projectFiles.Add(file);
        }

        var sectionMatcher = new ConfigSectionMatcher(projectFiles);

        foreach (ConfigFile file in GetUsedFiles(projectFiles, sectionMatcher, project, projectDirectoryPath))
            _files[file.Path] = file;

        var context = new ProjectContext(
            project,
            projectRules,
            projectRules
                .Where(f => f.Metadata is not null)
                .SelectMany(f => f.Metadata.ConfigOptions.Select(option => (option.Key, Rule: f)))
                .ToLookup(f => f.Key, f => f.Rule),
            sectionMatcher);

        foreach (Document document in project.Documents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Files generated during a build and files from packages are not affected by configuration of a repository.
            if (!IsUserSourceFile(document.FilePath, project, projectDirectoryPath))
                continue;

            if (_fileSystemFilter?.IsMatch(document.FilePath) == false)
                continue;

            SyntaxTree tree = await document.GetSyntaxTreeAsync(cancellationToken);

            AddSyntaxTree(tree, context, cancellationToken);
        }
    }

    // The compiler receives also files from parent directories that are not applied because of 'root = true' in a nested file.
    private IEnumerable<ConfigFile> GetUsedFiles(List<ConfigFile> files, ConfigSectionMatcher sectionMatcher, Project project, string projectDirectoryPath)
    {
        List<ConfigFile> parentFiles = files
            .Where(file => !file.IsGlobal
                && files.Any(f => f != file
                    && f.IsRoot
                    && !f.IsGlobal
                    && IsSameOrSubdirectory(Path.GetDirectoryName(file.Path), Path.GetDirectoryName(f.Path))))
            .ToList();

        if (parentFiles.Count == 0)
            return files;

        // Filter of source files is not considered because the file is still used by the project.
        HashSet<ConfigFile> appliedFiles = project.Documents
            .Where(f => IsUserSourceFile(f.FilePath, project, projectDirectoryPath))
            .SelectMany(f => sectionMatcher.GetFiles(f.FilePath))
            .ToHashSet();

        return files.Where(f => !parentFiles.Contains(f) || appliedFiles.Contains(f));
    }

    private void AddSyntaxTree(SyntaxTree tree, ProjectContext context, CancellationToken cancellationToken)
    {
        Project project = context.Project;
        CompilationOptions compilationOptions = project.CompilationOptions;
        AnalyzerConfigOptions configOptions = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
        var effectiveIds = new HashSet<string>();
        var configuredIds = new HashSet<string>();
        var suppressedIds = new HashSet<string>();

        _sourceFiles.Add(tree.FilePath);

        foreach (ConfigFile file in context.SectionMatcher.GetFiles(tree.FilePath))
            GetOrAdd(_filesByConfigFile, file).Add(tree.FilePath);

        foreach (RuleState rule in context.Rules)
        {
            string id = rule.Id;
            bool isRequiredOptionMissing = rule.RequiredOptions.Any()
                && !rule.RequiredOptions.Any(f => configOptions.TryGetValue(f, out _));

            // It is sufficient to set one of required options.
            if (isRequiredOptionMissing)
                rule.FilesWithoutRequiredOption.Add(tree.FilePath);

            if (IsConfigured(id, tree, compilationOptions, cancellationToken))
            {
                configuredIds.Add(id);
                rule.IsConfigured = true;
            }
            else
            {
                ReportDiagnostic? bulkSeverity = GetBulkSeverity(rule.Descriptor, configOptions);

                if (bulkSeverity is not null)
                    rule.HasBulkSeverity = true;

                if (bulkSeverity == ReportDiagnostic.Suppress)
                {
                    suppressedIds.Add(id);
                }
                else
                {
                    rule.UnconfiguredFiles.Add(tree.FilePath);
                }
            }

            if (!rule.Descriptor.IsEffective(tree, compilationOptions, cancellationToken)
                || suppressedIds.Contains(id))
            {
                continue;
            }

            rule.EffectiveFiles.Add(tree.FilePath);
            effectiveIds.Add(id);

            if (isRequiredOptionMissing)
                ((configuredIds.Contains(id)) ? rule.ProjectsWithoutRequiredOption : rule.ProjectsWithUndecidedOption).Add(project.Name);
        }

        foreach ((string id1, string id2) in RoslynatorRules.Conflicts)
        {
            if (effectiveIds.Contains(id1)
                && effectiveIds.Contains(id2))
            {
                RuleConflict conflict = GetOrAdd(_conflicts, (id1, id2));
                conflict.Projects.Add(project.Name);
                conflict.Files.Add(tree.FilePath);
            }
        }

        foreach (ConfigSection section in context.SectionMatcher.GetSections(tree.FilePath))
        {
            GetOrAdd(_filesBySection, section).Add(tree.FilePath);

            foreach (ConfigEntry entry in section.File.Entries.Where(f => f.Section == section.Name))
            {
                if (!context.RulesByOption.Contains(entry.Key)
                    || RoslynatorRules.SupplementaryOptions.Contains(entry.Key))
                {
                    continue;
                }

                // A rule that is explicitly disabled is a decision of a user.
                if (!context.RulesByOption[entry.Key].Any(f => effectiveIds.Contains(f.Id) || configuredIds.Contains(f.Id)))
                {
                    GetOrAdd(GetOrAdd(_ineffectiveOptions, entry.Key), section).Add(tree.FilePath);
                }
            }
        }
    }

    private static TValue GetOrAdd<TKey, TValue>(Dictionary<TKey, TValue> dictionary, TKey key) where TValue : new()
    {
        if (!dictionary.TryGetValue(key, out TValue value))
        {
            value = new TValue();
            dictionary[key] = value;
        }

        return value;
    }

    /// <summary>
    /// Gets severity of a rule that is decided by a user, or <c>null</c> if there is no such severity.
    /// </summary>
    public static ReportDiagnostic? GetConfiguredSeverity(DiagnosticDescriptor descriptor, SyntaxTree tree, Project project, CancellationToken cancellationToken)
    {
        if (IsConfigured(descriptor.Id, tree, project.CompilationOptions, cancellationToken))
            return descriptor.GetEffectiveSeverity(tree, project.CompilationOptions, cancellationToken);

        return GetBulkSeverity(descriptor, project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree));
    }

    private static bool IsConfigured(string id, SyntaxTree tree, CompilationOptions compilationOptions, CancellationToken cancellationToken)
    {
        SyntaxTreeOptionsProvider provider = compilationOptions.SyntaxTreeOptionsProvider;

        return compilationOptions.SpecificDiagnosticOptions.ContainsKey(id)
            || provider?.TryGetDiagnosticValue(tree, id, cancellationToken, out _) == true
            || provider?.TryGetGlobalDiagnosticValue(id, cancellationToken, out _) == true;
    }

    // Severity of a category or of all analyzers is applied only to rules that are enabled by default,
    // so it can disable a rule but it cannot enable it.
    private static ReportDiagnostic? GetBulkSeverity(DiagnosticDescriptor descriptor, AnalyzerConfigOptions configOptions)
    {
        if (!configOptions.TryGetValue($"dotnet_analyzer_diagnostic.category-{descriptor.Category.ToLowerInvariant()}.severity", out string value)
            && !configOptions.TryGetValue("dotnet_analyzer_diagnostic.severity", out value))
        {
            return null;
        }

        ReportDiagnostic? severity = value.ToLowerInvariant() switch
        {
            "none" => ReportDiagnostic.Suppress,
            "silent" => ReportDiagnostic.Hidden,
            "suggestion" => ReportDiagnostic.Info,
            "warning" => ReportDiagnostic.Warn,
            "error" => ReportDiagnostic.Error,
            _ => null,
        };

        return (descriptor.IsEnabledByDefault || severity == ReportDiagnostic.Suppress) ? severity : null;
    }

    private RuleState GetOrAddRule(DiagnosticDescriptor descriptor)
    {
        if (!_rules.TryGetValue(descriptor.Id, out RuleState rule))
        {
            RoslynatorRules.Analyzers.TryGetValue(descriptor.Id, out AnalyzerMetadata metadata);

            rule = new RuleState(descriptor, metadata);
            _rules.Add(descriptor.Id, rule);
        }

        return rule;
    }

    public string GetDisplayPath(string path)
    {
        return (IsInRepository(path))
            ? path.Substring(_repositoryDirectoryPath.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            : path;
    }

    private static string FindRepositoryDirectory(string path)
    {
        while (path is not null)
        {
            string gitPath = Path.Combine(path, ".git");

            // '.git' is a file in a worktree and in a submodule
            if (Directory.Exists(gitPath)
                || File.Exists(gitPath))
            {
                return path;
            }

            path = Path.GetDirectoryName(path);
        }

        return null;
    }

    // Config files from SDK and packages are ignored.
    private bool IsUserConfigFile(string path, string projectDirectoryPath)
    {
        if (path is null
            || Path.GetFileName(path) is not (".editorconfig" or ".globalconfig"))
        {
            return false;
        }

        string directoryPath = Path.GetDirectoryName(path);

        return IsSameOrSubdirectory(directoryPath, projectDirectoryPath)
            || IsUserDirectory(directoryPath, projectDirectoryPath);
    }

    private bool IsUserSourceFile(string path, Project project, string projectDirectoryPath)
    {
        if (path is null)
            return false;

        string directoryPath = Path.GetDirectoryName(path);

        // Path of the assembly in the intermediate directory, which does not have to be in the project directory
        string intermediateAssemblyPath = project.CompilationOutputInfo.AssemblyPath;

        return IsUserDirectory(directoryPath, projectDirectoryPath)
            && !IsSameOrSubdirectory(Path.Combine(projectDirectoryPath, "obj"), directoryPath)
            && (intermediateAssemblyPath is null
                || !IsSameOrSubdirectory(Path.GetDirectoryName(intermediateAssemblyPath), directoryPath));
    }

    private bool IsUserDirectory(string directoryPath, string projectDirectoryPath)
    {
        return IsSameOrSubdirectory(projectDirectoryPath, directoryPath)
            || IsSameOrSubdirectory(_repositoryDirectoryPath, directoryPath);
    }

    private static bool IsSameOrSubdirectory(string directoryPath, string otherDirectoryPath)
    {
        return AddSeparator(otherDirectoryPath).StartsWith(AddSeparator(directoryPath), _pathComparison);

        static string AddSeparator(string path)
        {
            return path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        }
    }

    private sealed record ProjectContext(
        Project Project,
        ImmutableArray<RuleState> Rules,
        ILookup<string, RuleState> RulesByOption,
        ConfigSectionMatcher SectionMatcher);
}
