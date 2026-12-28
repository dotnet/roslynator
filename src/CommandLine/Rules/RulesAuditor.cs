// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Metadata;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Compares configuration with a list of rules. Source code is not analyzed.
/// </summary>
internal sealed class RulesAuditor
{
    private const int MaxDisplayedItems = 3;

    private static readonly StringComparison _pathComparison = (FileSystemHelpers.IsCaseSensitive)
        ? StringComparison.Ordinal
        : StringComparison.OrdinalIgnoreCase;

    private static readonly StringComparer _pathComparer = (FileSystemHelpers.IsCaseSensitive)
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;

    private readonly string _repositoryDirectoryPath;
    private readonly FileSystemFilter _fileSystemFilter;
    private readonly Dictionary<string, RuleState> _rules = [];
    private readonly Dictionary<string, ConfigFile> _files = [];
    private readonly Dictionary<(string, string), HashSet<string>> _conflicts = [];

    private readonly HashSet<string> _auditedProjects = new(_pathComparer);
    private readonly HashSet<string> _incompleteProjects = new(_pathComparer);
    private readonly Dictionary<string, ImmutableArray<string>> _unauditedProjects = [];

    // Config files that are applied to a source file that is excluded from the audit.
    private readonly HashSet<string> _filesWithExcludedSources = [];

    // Edits that would override a severity which is already configured for a source file.
    private readonly HashSet<ConfigFileEdit> _overridingEdits = [];

    // Source files where an option is set and no rule that uses the option is enabled or configured.
    private readonly Dictionary<string, Dictionary<ConfigSection, HashSet<string>>> _ineffectiveOptions = [];

    /// <summary>
    /// Initializes a new instance of <see cref="RulesAuditor"/>.
    /// </summary>
    /// <param name="rootDirectoryPath">Path to a directory of audited project or solution.</param>
    /// <param name="fileSystemFilter">Filter of source files.</param>
    public RulesAuditor(string rootDirectoryPath, FileSystemFilter fileSystemFilter = null)
    {
        _repositoryDirectoryPath = FindRepositoryDirectory(rootDirectoryPath) ?? rootDirectoryPath;
        _fileSystemFilter = fileSystemFilter;
    }

    public bool HasRules => _rules.Count > 0;

    /// <summary>
    /// Rules that are newer than the command-line tool, so it is not known whether they require an option.
    /// </summary>
    public IEnumerable<string> UnknownRules
    {
        get
        {
            return _rules.Keys
                .Where(f => !RoslynatorRules.Analyzers.ContainsKey(f))
                .OrderBy(f => f, StringComparer.Ordinal);
        }
    }

    /// <summary>
    /// Adds a project to the audit.
    /// </summary>
    /// <param name="project">Project whose configuration is audited.</param>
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
        ((isComplete) ? _auditedProjects : _incompleteProjects).Add(project.FilePath);

        ImmutableArray<RuleState> projectRules = descriptors
            .Where(f => RoslynatorRules.IsRoslynatorId(f.Id))
            .GroupBy(f => f.Id)
            .Select(f => GetOrAddRule(f.First()))
            .ToImmutableArray();

        if (projectRules.IsEmpty)
            return;

        string projectDirectoryPath = Path.GetDirectoryName(project.FilePath);
        var projectFiles = new List<ConfigFile>();

        foreach (AnalyzerConfigDocument document in project.AnalyzerConfigDocuments)
        {
            if (!IsUserConfigFile(document.FilePath, projectDirectoryPath))
                continue;

            if (!_files.TryGetValue(document.FilePath, out ConfigFile file))
            {
                SourceText text = await document.GetTextAsync(cancellationToken);

                file = ConfigFile.Parse(document.FilePath, text.ToString());
                _files.Add(document.FilePath, file);
            }

            projectFiles.Add(file);
        }

        var context = new ProjectContext(
            project,
            projectRules,
            projectRules
                .Where(f => f.Metadata is not null)
                .SelectMany(f => f.Metadata.ConfigOptions.Select(option => (option.Key, Rule: f)))
                .ToLookup(f => f.Key, f => f.Rule),
            new ConfigSectionMatcher(projectFiles));

        foreach (Document document in project.Documents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Files generated during a build and files from packages are not affected by configuration of a repository.
            if (!IsUserSourceFile(document.FilePath, project, projectDirectoryPath))
                continue;

            if (_fileSystemFilter?.IsMatch(document.FilePath) == false)
            {
                _filesWithExcludedSources.UnionWith(projectFiles
                    .Where(f => f.IsGlobal || IsSameOrSubdirectory(Path.GetDirectoryName(f.Path), Path.GetDirectoryName(document.FilePath)))
                    .Select(f => f.Path));

                continue;
            }

            SyntaxTree tree = await document.GetSyntaxTreeAsync(cancellationToken);

            AddSyntaxTree(tree, context, cancellationToken);
        }
    }

    private void AddSyntaxTree(SyntaxTree tree, ProjectContext context, CancellationToken cancellationToken)
    {
        Project project = context.Project;
        CompilationOptions compilationOptions = project.CompilationOptions;
        AnalyzerConfigOptions configOptions = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
        var effectiveIds = new HashSet<string>();
        var configuredIds = new HashSet<string>();
        var suppressedIds = new HashSet<string>();

        foreach (RuleState rule in context.Rules)
        {
            string id = rule.Descriptor.Id;

            if (IsConfigured(id, tree, compilationOptions, cancellationToken))
            {
                configuredIds.Add(id);
                rule.IsConfigured = true;
            }
            else if (IsSuppressedInBulk(rule.Descriptor, configOptions))
            {
                suppressedIds.Add(id);
            }
            else
            {
                rule.IsUnconfigured = true;
            }

            if (!rule.Descriptor.IsEffective(tree, compilationOptions, cancellationToken)
                || suppressedIds.Contains(id))
            {
                continue;
            }

            rule.IsEffective = true;
            effectiveIds.Add(id);

            // It is sufficient to set one of required options.
            if (rule.RequiredOptions.Any()
                && !rule.RequiredOptions.Any(f => configOptions.TryGetValue(f, out _)))
            {
                ((configuredIds.Contains(id)) ? rule.ProjectsWithoutRequiredOption : rule.ProjectsWithUndecidedOption).Add(project.Name);
            }
        }

        foreach ((string id1, string id2) in RoslynatorRules.Conflicts)
        {
            if (effectiveIds.Contains(id1)
                && effectiveIds.Contains(id2))
            {
                GetOrAdd(_conflicts, (id1, id2)).Add(project.Name);
            }
        }

        ImmutableArray<ConfigSection> sections = context.SectionMatcher.GetSections(tree.FilePath).ToImmutableArray();

        foreach (ConfigSection section in sections)
        {
            foreach (ConfigEntry entry in section.File.Entries.Where(f => f.Section == section.Name))
            {
                if (!context.RulesByOption.Contains(entry.Key)
                    || RoslynatorRules.SupplementaryOptions.Contains(entry.Key))
                {
                    continue;
                }

                foreach (string id in context.RulesByOption[entry.Key].Select(f => f.Descriptor.Id).Where(f => configuredIds.Contains(f) || suppressedIds.Contains(f)))
                {
                    var edit = new ConfigFileEdit(section.File.Path, entry.LineIndex, id);

                    if (!IsOverridden(edit, section.File, sections))
                        _overridingEdits.Add(edit);
                }

                // A rule that is explicitly disabled is a decision of a user.
                if (!context.RulesByOption[entry.Key].Any(f => effectiveIds.Contains(f.Descriptor.Id) || configuredIds.Contains(f.Descriptor.Id)))
                {
                    GetOrAdd(GetOrAdd(_ineffectiveOptions, entry.Key), section).Add(tree.FilePath);
                }
            }
        }
    }

    // Determines whether a source file has a severity that has precedence over the severity added by the edit.
    private static bool IsOverridden(ConfigFileEdit edit, ConfigFile file, ImmutableArray<ConfigSection> sections)
    {
        int lineIndex = file.GetInsertionLine(edit);

        return sections.Any(section => section.File.Entries.Any(entry => entry.RuleId == edit.EnabledRuleId
            && entry.Section == section.Name
            && RoslynatorRules.IsValidSeverity(entry.Value)
            && ((section.File == file) ? entry.LineIndex > lineIndex : HasPrecedence(section.File, file))));

        static bool HasPrecedence(ConfigFile file, ConfigFile otherFile)
        {
            return !file.IsGlobal
                && (otherFile.IsGlobal || Path.GetDirectoryName(file.Path).Length > Path.GetDirectoryName(otherFile.Path).Length);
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

    private static bool IsConfigured(string id, SyntaxTree tree, CompilationOptions compilationOptions, CancellationToken cancellationToken)
    {
        SyntaxTreeOptionsProvider provider = compilationOptions.SyntaxTreeOptionsProvider;

        return compilationOptions.SpecificDiagnosticOptions.ContainsKey(id)
            || provider?.TryGetDiagnosticValue(tree, id, cancellationToken, out _) == true
            || provider?.TryGetGlobalDiagnosticValue(id, cancellationToken, out _) == true;
    }

    // Severity of a category or of all analyzers is applied only to rules that are enabled by default,
    // so it can disable a rule but it cannot enable it.
    private static bool IsSuppressedInBulk(DiagnosticDescriptor descriptor, AnalyzerConfigOptions configOptions)
    {
        return (configOptions.TryGetValue($"dotnet_analyzer_diagnostic.category-{descriptor.Category.ToLowerInvariant()}.severity", out string value)
            || configOptions.TryGetValue("dotnet_analyzer_diagnostic.severity", out value))
            && string.Equals(value, "none", StringComparison.OrdinalIgnoreCase);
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

    public ImmutableArray<RuleIssue> GetIssues()
    {
        var issues = new List<RuleIssue>();

        foreach (ConfigFile file in _files.Values)
        {
            issues.AddRange(GetRulesWithoutAnalyzer(file));
            issues.AddRange(GetDuplicateKeys(file));
            issues.AddRange(GetInvalidEntries(file));
        }

        issues.AddRange(GetIneffectiveOptions());

        foreach (RuleState rule in _rules.Values.Where(f => f.ProjectsWithoutRequiredOption.Count > 0 || f.ProjectsWithUndecidedOption.Count > 0))
        {
            // The rule can be enabled by default, which is not a decision of a user.
            bool isUndecided = rule.ProjectsWithoutRequiredOption.Count == 0;
            HashSet<string> projects = (isUndecided) ? rule.ProjectsWithUndecidedOption : rule.ProjectsWithoutRequiredOption;

            IEnumerable<string> options = rule.RequiredOptions.Select(f => $"{f} = {RoslynatorRules.Options[f].DefaultValuePlaceholder}");

            issues.Add(new RuleIssue(
                (isUndecided) ? RuleIssueKind.UndecidedOption : RuleIssueKind.MissingRequiredOption,
                rule.Descriptor.Id,
                $"Rule is enabled but it does nothing without option {string.Join(" or ", options)} ({JoinProjects(projects)})"));
        }

        foreach (KeyValuePair<(string Id1, string Id2), HashSet<string>> kvp in _conflicts)
        {
            issues.Add(new RuleIssue(
                RuleIssueKind.ConflictingRules,
                kvp.Key.Id1,
                $"Rule contradicts {kvp.Key.Id2} ({GetTitle(kvp.Key.Id2)}) and both are enabled ({JoinProjects(kvp.Value)})"));
        }

        // Rules that will be enabled because of their option are already reported.
        ImmutableHashSet<string> reportedIds = issues
            .SelectMany(f => f.Edits)
            .Select(f => f.EnabledRuleId)
            .Where(f => f is not null)
            .ToImmutableHashSet();

        foreach (RuleState rule in _rules.Values)
        {
            string id = rule.Descriptor.Id;

            if (rule.Descriptor.IsEnabledByDefault
                || !rule.IsUnconfigured
                || (rule.Metadata is not null && RoslynatorRules.IsRemoved(rule.Metadata))
                || reportedIds.Contains(id))
            {
                continue;
            }

            if (rule.IsConfigured)
            {
                issues.Add(new RuleIssue(RuleIssueKind.PartiallyConfiguredRule, id, $"{GetTitle(id)} ({GetConfiguredFiles(id)})"));
            }
            else
            {
                issues.Add(new RuleIssue(RuleIssueKind.UndecidedRule, id, GetTitle(id)));
            }
        }

        return issues
            .Select(f => RemoveForbiddenEdits(f))
            .OrderBy(f => f.Kind)
            .ThenBy(f => f.FilePath, StringComparer.Ordinal)
            .ThenBy(f => f.LineIndex)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    private RuleIssue RemoveForbiddenEdits(RuleIssue issue)
    {
        if (issue.Edits.IsEmpty)
            return issue;

        if (!issue.Edits.All(f => IsSameOrSubdirectory(_repositoryDirectoryPath, Path.GetDirectoryName(f.FilePath))))
        {
            return issue with
            {
                Edits = ImmutableArray<ConfigFileEdit>.Empty,
                Message = issue.Message + ". The file is outside of the repository so it has to be changed manually",
            };
        }

        // Overridden line has no effect so it can be removed regardless of who uses the file.
        if (issue.Kind == RuleIssueKind.DuplicateKey)
            return issue;

        ImmutableArray<string> projects = GetUnauditedProjects(issue.FilePath);

        if (projects.Any())
        {
            return issue with
            {
                Edits = ImmutableArray<ConfigFileEdit>.Empty,
                Restriction = $"File '{GetDisplayPath(issue.FilePath)}' can be also used by projects that are not audited or not restored ({Join(projects)}), so rules cannot be automatically enabled or removed in it.",
            };
        }

        if (issue.Kind == RuleIssueKind.IneffectiveOption)
        {
            if (_filesWithExcludedSources.Contains(issue.FilePath))
            {
                return issue with
                {
                    Edits = ImmutableArray<ConfigFileEdit>.Empty,
                    Restriction = $"File '{GetDisplayPath(issue.FilePath)}' is also used by source files that are not audited, so rules cannot be automatically enabled in it.",
                };
            }

            if (issue.Edits.Any(f => _overridingEdits.Contains(f)))
            {
                return issue with
                {
                    Edits = issue.Edits.RemoveAll(f => _overridingEdits.Contains(f)),
                    Message = issue.Message + ". Enabling it here would override its severity that is already configured for some files",
                };
            }
        }

        return issue;
    }

    // Configuration can be used by a project that has different version of analyzers, for example a project from another solution.
    private ImmutableArray<string> GetUnauditedProjects(string configFilePath)
    {
        if (!_unauditedProjects.TryGetValue(configFilePath, out ImmutableArray<string> names))
        {
            names = ProjectFinder.FindProjects(configFilePath)
                .Where(f => !_auditedProjects.Contains(f) || _incompleteProjects.Contains(f))
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .ToImmutableArray();

            _unauditedProjects.Add(configFilePath, names);
        }

        return names;
    }

    private IEnumerable<RuleIssue> GetRulesWithoutAnalyzer(ConfigFile file)
    {
        foreach (ConfigEntry entry in file.Entries.Where(f => IsRuleWithoutAnalyzer(f)))
        {
            string message;

            // Unknown id can be a typo, so it is not known what should be done with the entry.
            var canRemove = false;

            if (RoslynatorRules.Analyzers.TryGetValue(entry.RuleId, out AnalyzerMetadata metadata))
            {
                message = metadata.Title;

                if (!string.IsNullOrEmpty(metadata.ObsoleteMessage))
                    message += $" ({metadata.ObsoleteMessage})";

                canRemove = true;
            }
            else
            {
                message = "Unknown id, check that it is correct";
            }

            yield return new RuleIssue(RuleIssueKind.RuleWithoutAnalyzer, entry.RuleId, message, file.Path, entry.LineIndex)
            {
                Edits = (canRemove) ? [new ConfigFileEdit(file.Path, entry.LineIndex)] : [],
            };
        }
    }

    // An existing rule is ignored because its package just does not have to be referenced.
    // The entry still has an effect if a project uses older version of analyzers.
    private bool IsRuleWithoutAnalyzer(ConfigEntry entry)
    {
        return entry.RuleId is not null
            && RoslynatorRules.HasRoslynatorPrefix(entry.RuleId)
            && !_rules.ContainsKey(entry.RuleId)
            && (!RoslynatorRules.Analyzers.TryGetValue(entry.RuleId, out AnalyzerMetadata metadata)
                || RoslynatorRules.IsRemoved(metadata));
    }

    private IEnumerable<RuleIssue> GetDuplicateKeys(ConfigFile file)
    {
        foreach (IGrouping<(string, string), ConfigEntry> grouping in GetActiveEntries(file)
            // Valid value is never removed in favor of an invalid one.
            .Where(f => !IsOutsideSection(file, f) && !IsInvalid(f))
            .GroupBy(f => (f.Section, f.Key)))
        {
            ConfigEntry last = grouping.Last();

            foreach (ConfigEntry entry in grouping.Where(f => f != last))
            {
                yield return new RuleIssue(
                    RuleIssueKind.DuplicateKey,
                    null,
                    $"{entry.Key} is overridden on line {last.LineIndex + 1}",
                    file.Path,
                    entry.LineIndex)
                {
                    Edits = ImmutableArray.Create(new ConfigFileEdit(file.Path, entry.LineIndex)),
                };
            }
        }
    }

    private IEnumerable<RuleIssue> GetInvalidEntries(ConfigFile file)
    {
        foreach (ConfigEntry entry in GetActiveEntries(file))
        {
            if (IsOutsideSection(file, entry))
            {
                yield return new RuleIssue(
                    RuleIssueKind.EntryOutsideSection,
                    null,
                    $"{entry.Key} has no effect because it is not in a section such as [*.cs]",
                    file.Path,
                    entry.LineIndex);
            }
            else if (!IsInvalid(entry))
            {
                continue;
            }
            else if (entry.RuleId is not null)
            {
                yield return new RuleIssue(
                    RuleIssueKind.InvalidSeverity,
                    null,
                    $"{entry.Key} has invalid value '{entry.Value}'. Allowed values are {string.Join("|", RoslynatorRules.Severities)}",
                    file.Path,
                    entry.LineIndex);
            }
            else
            {
                yield return new RuleIssue(
                    RuleIssueKind.InvalidOptionValue,
                    null,
                    $"{entry.Key} has invalid value '{entry.Value}'. Allowed values are {RoslynatorRules.Options[entry.Key].DefaultValuePlaceholder}",
                    file.Path,
                    entry.LineIndex);
            }
        }
    }

    private static bool IsInvalid(ConfigEntry entry)
    {
        if (entry.RuleId is not null)
            return !RoslynatorRules.IsValidSeverity(entry.Value);

        return RoslynatorRules.Options.TryGetValue(entry.Key, out AnalyzerOptionMetadata option)
            && !RoslynatorRules.IsValidValue(option, entry.Value);
    }

    private static bool IsOutsideSection(ConfigFile file, ConfigEntry entry)
    {
        return entry.Section.Length == 0
            && !file.IsGlobal;
    }

    private IEnumerable<ConfigEntry> GetActiveEntries(ConfigFile file)
    {
        return file.Entries.Where(f => ((f.RuleId is not null)
            ? RoslynatorRules.IsRoslynatorId(f.RuleId)
            : f.Key.StartsWith("roslynator_", StringComparison.Ordinal))
            && !IsRuleWithoutAnalyzer(f));
    }

    private IEnumerable<RuleIssue> GetIneffectiveOptions()
    {
        foreach (KeyValuePair<string, Dictionary<ConfigSection, HashSet<string>>> kvp in _ineffectiveOptions)
        {
            string key = kvp.Key;

            List<(RuleState Rule, bool IsRequired)> rules = _rules.Values
                .Where(f => f.Metadata?.ConfigOptions.Any(option => option.Key == key) == true)
                .Select(f => (f, f.RequiredOptions.Contains(key)))
                .ToList();

            // The rule is enabled only for a part of source files on purpose.
            if (rules.Any(f => f.Rule.IsEffective))
                continue;

            List<string> ids = rules.Where(f => f.IsRequired).Select(f => f.Rule.Descriptor.Id).ToList();

            // Rule that requires another option would do nothing.
            if (ids.Count == 0
                && rules.Count == 1
                && rules[0].Rule.RequiredOptions.IsEmpty)
            {
                ids.Add(rules[0].Rule.Descriptor.Id);
            }

            // Entry with invalid severity would override the new one.
            ids.RemoveAll(id => _files.Values.Any(f => f.Entries.Any(entry => entry.RuleId == id && IsInvalid(entry))));

            string message = $"{key} is set but {string.Join(", ", rules.Select(f => f.Rule.Descriptor.Id))} is not enabled";
            var coveredPaths = new HashSet<string>();

            // Rule is enabled in as few sections as possible, starting with the one that is applied to most of the files.
            foreach (KeyValuePair<ConfigSection, HashSet<string>> section in kvp.Value
                .OrderByDescending(f => f.Value.Count)
                .ThenBy(f => f.Key.File.Path.Length)
                .ThenBy(f => f.Key.File.Path, StringComparer.Ordinal))
            {
                int count = coveredPaths.Count;
                coveredPaths.UnionWith(section.Value);

                if (coveredPaths.Count == count)
                    continue;

                ConfigFile file = section.Key.File;
                ConfigEntry entry = file.Entries.Last(f => f.Section == section.Key.Name && f.Key == key);

                yield return new RuleIssue(RuleIssueKind.IneffectiveOption, null, message, file.Path, entry.LineIndex)
                {
                    Edits = ids.Select(id => new ConfigFileEdit(file.Path, entry.LineIndex, id)).ToImmutableArray(),
                };
            }
        }
    }

    private string GetTitle(string id) => _rules[id].Descriptor.Title.ToString();

    private string GetConfiguredFiles(string id)
    {
        List<string> paths = _files.Values
            .Where(f => f.Entries.Any(entry => entry.RuleId == id && !IsOutsideSection(f, entry)))
            .Select(f => GetDisplayPath(f.Path))
            .ToList();

        return (paths.Count > 0)
            ? $"configured only in {Join(paths)}"
            : "configured only in some of the projects";
    }

    private static string JoinProjects(HashSet<string> names)
    {
        return $"{((names.Count == 1) ? "project" : "projects")} {Join(names)}";
    }

    private static string Join(IReadOnlyCollection<string> values)
    {
        string text = string.Join(", ", values.OrderBy(f => f, StringComparer.Ordinal).Take(MaxDisplayedItems));

        return (values.Count > MaxDisplayedItems)
            ? $"{text} and {values.Count - MaxDisplayedItems} more"
            : text;
    }

    public string GetDisplayPath(string path)
    {
        return (IsSameOrSubdirectory(_repositoryDirectoryPath, Path.GetDirectoryName(path)))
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

    private sealed class RuleState
    {
        public RuleState(DiagnosticDescriptor descriptor, AnalyzerMetadata metadata)
        {
            Descriptor = descriptor;
            Metadata = metadata;

            RequiredOptions = metadata?.ConfigOptions.Where(f => f.IsRequired).Select(f => f.Key).ToImmutableArray()
                ?? ImmutableArray<string>.Empty;
        }

        public DiagnosticDescriptor Descriptor { get; }

        public AnalyzerMetadata Metadata { get; }

        public ImmutableArray<string> RequiredOptions { get; }

        /// <summary>
        /// Severity is specified for at least one source file.
        /// </summary>
        public bool IsConfigured { get; set; }

        /// <summary>
        /// Severity is not specified for at least one source file.
        /// </summary>
        public bool IsUnconfigured { get; set; }

        public bool IsEffective { get; set; }

        /// <summary>
        /// Projects where the rule has configured severity but its required option is not set.
        /// </summary>
        public HashSet<string> ProjectsWithoutRequiredOption { get; } = [];

        /// <summary>
        /// Projects where the rule is only enabled by default and its required option is not set.
        /// </summary>
        public HashSet<string> ProjectsWithUndecidedOption { get; } = [];
    }
}
