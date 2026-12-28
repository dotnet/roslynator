// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rules;
using Roslynator.Metadata;
using Xunit;
using static Roslynator.CommandLine.Tests.RulesTestHelpers;

namespace Roslynator.CommandLine.Tests;

public static class RulesAuditorTests
{
    [Fact]
    public static void Metadata_ContainsConflictingRules()
    {
        foreach ((string id1, string id2) in RoslynatorRules.Conflicts)
        {
            Assert.False(RoslynatorRules.IsRemoved(RoslynatorRules.Analyzers[id1]));
            Assert.False(RoslynatorRules.IsRemoved(RoslynatorRules.Analyzers[id2]));
        }

        Assert.True(RoslynatorRules.IsRemoved(RoslynatorRules.Analyzers["RCS0004"]));
        Assert.Contains(new AnalyzerConfigOption("roslynator_empty_string_style", true), RoslynatorRules.Analyzers["RCS1078"].ConfigOptions);
    }

    [Fact]
    public static async Task DisabledRuleWithoutSeverity_IsUndecided()
    {
        RuleIssue issue = Assert.Single(await AuditAsync("", ("RCS1208", false), ("RCS1001", true)));

        Assert.Equal((RuleIssueKind.UndecidedRule, "RCS1208"), (issue.Kind, issue.RuleId));
        Assert.Empty(issue.Edits);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("suggestion")]
    public static async Task DisabledRuleWithSeverity_IsDecided(string severity)
    {
        Assert.Empty(await AuditAsync($"dotnet_diagnostic.RCS1208.severity = {severity}", ("RCS1208", false)));
    }

    [Fact]
    public static async Task DisabledRuleInNoWarn_IsDecided()
    {
        Assert.Empty(await AuditAsync(
            [(".editorconfig", "root = true")],
            ["A.cs"],
            noWarn: "RCS1208",
            ("RCS1208", false)));
    }

    [Fact]
    public static async Task RequiredOptionNotSet()
    {
        RuleIssue issue = Assert.Single(await AuditAsync("dotnet_diagnostic.RCS1078.severity = warning", ("RCS1078", false)));

        Assert.Equal((RuleIssueKind.MissingRequiredOption, "RCS1078"), (issue.Kind, issue.RuleId));
        Assert.Contains("roslynator_empty_string_style", issue.Message);
        Assert.Empty(issue.Edits);
    }

    [Theory]
    [InlineData("dotnet_diagnostic.RCS1078.severity = warning\nroslynator_empty_string_style = literal", "RCS1078")]
    [InlineData("dotnet_diagnostic.RCS1016.severity = warning\nroslynator_use_block_body_when_expression_spans_over_multiple_lines = true", "RCS1016")]
    public static async Task RequiredOptionSet(string config, string id)
    {
        Assert.Empty(await AuditAsync(config, (id, false)));
    }

    [Fact]
    public static async Task OptionOfDisabledRule_RuleIsEnabled()
    {
        const string config = "roslynator_empty_string_style = literal";

        ImmutableArray<RuleIssue> issues = await AuditAsync(config, ("RCS1078", false));

        // The rule is not reported again as undecided.
        RuleIssue issue = Assert.Single(issues);
        Assert.Equal(RuleIssueKind.IneffectiveOption, issue.Kind);

        string fixedConfig = Fix(config, issues);

        Assert.Equal(config + "\ndotnet_diagnostic.RCS1078.severity = suggestion", fixedConfig);
        Assert.Empty(await AuditAsync(fixedConfig, ("RCS1078", false)));
    }

    [Fact]
    public static async Task OptionOfExplicitlyDisabledRule_IsIgnored()
    {
        Assert.Empty(await AuditAsync("roslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = none", ("RCS1078", false)));
    }

    [Fact]
    public static async Task OptionOfUnavailableRule_IsIgnored()
    {
        Assert.Empty(await AuditAsync("roslynator_equals_token_new_line = before", ("RCS1001", true)));
    }

    [Fact]
    public static async Task OptionSharedByMoreRules_RuleThatRequiresOptionIsEnabled()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync("roslynator_arrow_token_new_line = before", ("RCS0032", false), ("RCS0062", false));

        RuleIssue issue = Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption);
        Assert.Equal("RCS0032", Assert.Single(issue.Edits).EnabledRuleId);

        Assert.Equal("RCS0062", Assert.Single(issues, f => f.Kind == RuleIssueKind.UndecidedRule).RuleId);
    }

    [Fact]
    public static async Task OptionInNestedFile_RuleIsEnabledInParentFile()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [
                (".editorconfig", "root = true\n[*.cs]\nroslynator_empty_string_style = literal"),
                ("sub/.editorconfig", "[*.cs]\nroslynator_empty_string_style = field"),
            ],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1078", false));

        Assert.Equal(GetPath(".editorconfig"), Assert.Single(issues).FilePath);
    }

    [Fact]
    public static async Task RemovedRule()
    {
        const string config = "dotnet_diagnostic.RCS0004.severity = none\ndotnet_diagnostic.RCS1001.severity = none";

        ImmutableArray<RuleIssue> issues = await AuditAsync(config, ("RCS1001", true));

        Assert.Equal(RuleIssueKind.RuleWithoutAnalyzer, Assert.Single(issues).Kind);
        Assert.Equal("dotnet_diagnostic.RCS1001.severity = none", Fix(config, issues));
    }

    [Theory]
    [InlineData("RCS1999")]
    [InlineData("RCS10011")]
    public static async Task UnknownRule_IsNotRemoved(string id)
    {
        RuleIssue issue = Assert.Single(await AuditAsync($"dotnet_diagnostic.{id}.severity = none", ("RCS1001", true)));

        Assert.Equal((RuleIssueKind.RuleWithoutAnalyzer, id), (issue.Kind, issue.RuleId));
        Assert.Empty(issue.Edits);
    }

    [Theory]
    [InlineData("RCS0044")]
    [InlineData("CA1000")]
    public static async Task RuleFromPackageThatIsNotReferenced_IsIgnored(string id)
    {
        Assert.Empty(await AuditAsync($"dotnet_diagnostic.{id}.severity = none", ("RCS1001", true)));
    }

    [Fact]
    public static async Task RemovedRule_StillInReferencedAnalyzers_IsIgnored()
    {
        Assert.Empty(await AuditAsync("dotnet_diagnostic.RCS0004.severity = none", ("RCS0004", false)));
    }

    [Fact]
    public static async Task DuplicateKey_LastOneIsPreserved()
    {
        const string config = "dotnet_diagnostic.RCS1001.severity = none\nindent_size = 4\nindent_size = 2\ndotnet_diagnostic.rcs1001.severity = error\n";

        ImmutableArray<RuleIssue> issues = await AuditAsync(config, ("RCS1001", true));

        Assert.Equal(RuleIssueKind.DuplicateKey, Assert.Single(issues).Kind);
        Assert.Equal("indent_size = 4\nindent_size = 2\ndotnet_diagnostic.rcs1001.severity = error\n", Fix(config, issues));
    }

    [Fact]
    public static async Task ConflictingRules()
    {
        RuleIssue issue = Assert.Single(await AuditAsync("dotnet_diagnostic.RCS1111.severity = warning", ("RCS1031", true), ("RCS1111", false)));

        Assert.Equal(RuleIssueKind.ConflictingRules, issue.Kind);
        Assert.Empty(issue.Edits);
    }

    [Fact]
    public static async Task ConflictingRulesInDifferentDirectories_AreIgnored()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [
                ("a/.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS0044.severity = warning"),
                ("b/.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS0045.severity = warning"),
            ],
            ["a/A.cs", "b/B.cs"],
            noWarn: null,
            ("RCS0044", false),
            ("RCS0045", false));

        Assert.DoesNotContain(issues, f => f.Kind == RuleIssueKind.ConflictingRules);
    }

    [Fact]
    public static async Task GeneratedFilesAndExternalConfigFiles_AreIgnored()
    {
        Assert.Empty(await AuditAsync(
            [
                ("src/.editorconfig", "[*.cs]\nroslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = warning"),
                ("../packages/x/.globalconfig", "is_global = true\ndotnet_diagnostic.RCS0004.severity = none"),
            ],
            ["src/A.cs", "obj/B.cs", "../packages/x/C.cs"],
            noWarn: null,
            ("RCS1078", true)));
    }

    [Fact]
    public static async Task RuleConfiguredOnlyInDirectory_IsPartiallyConfigured()
    {
        RuleIssue issue = Assert.Single(await AuditAsync(
            [("sub/.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS1208.severity = none")],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1208", false)));

        Assert.Equal(RuleIssueKind.PartiallyConfiguredRule, issue.Kind);
        Assert.Contains(Path.Combine("sub", ".editorconfig"), issue.Message);
        Assert.True(issue.IsUndecided);
    }

    [Theory]
    [InlineData("dotnet_analyzer_diagnostic.severity = none")]
    [InlineData("dotnet_analyzer_diagnostic.category-roslynator.severity = none")]
    public static async Task RuleSuppressedInBulk_IsNotEffective(string config)
    {
        Assert.Empty(await AuditAsync(config, ("RCS1254", true)));
    }

    [Fact]
    public static async Task RuleSuppressedInBulk_ExplicitSeverityHasPrecedence()
    {
        RuleIssue issue = Assert.Single(await AuditAsync(
            "dotnet_analyzer_diagnostic.severity = none\ndotnet_diagnostic.RCS1254.severity = warning",
            ("RCS1254", true)));

        Assert.Equal(RuleIssueKind.MissingRequiredOption, issue.Kind);
    }

    [Fact]
    public static async Task BulkSeverity_DoesNotDecideDisabledRule()
    {
        RuleIssue issue = Assert.Single(await AuditAsync("dotnet_analyzer_diagnostic.severity = warning", ("RCS1208", false)));

        Assert.Equal(RuleIssueKind.UndecidedRule, issue.Kind);
    }

    [Fact]
    public static async Task RuleDisabledInBulk_IsDecided()
    {
        Assert.Empty(await AuditAsync("dotnet_analyzer_diagnostic.severity = none", ("RCS1208", false)));
    }

    [Theory]
    [InlineData("[*.cs]\nroslynator_empty_string_style = literal\ndotnet_analyzer_diagnostic.severity = none")]
    [InlineData("[*.cs]\nroslynator_empty_string_style = literal\n[sub/*.cs]\ndotnet_analyzer_diagnostic.category-roslynator.severity = none")]
    public static async Task RuleDisabledInBulk_IsNotEnabled(string config)
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync([(".editorconfig", config)], ["A.cs", "sub/B.cs"], noWarn: null, ("RCS1078", false));

        Assert.Empty(Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption).Edits);
    }

    [Fact]
    public static async Task RuleWithInvalidSeverity_IsNotEnabled()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            "roslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = unknown",
            ("RCS1078", false));

        Assert.Contains(issues, f => f.Kind == RuleIssueKind.InvalidSeverity);
        Assert.Empty(Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption).Edits);
    }

    [Fact]
    public static async Task InvalidOptionValue()
    {
        RuleIssue issue = Assert.Single(await AuditAsync(
            "dotnet_diagnostic.RCS1078.severity = warning\nroslynator_empty_string_style = invalid",
            ("RCS1078", false)));

        Assert.Equal(RuleIssueKind.InvalidOptionValue, issue.Kind);
        Assert.Contains("literal", issue.Message);
    }

    [Theory]
    [InlineData("roslynator_max_line_length", "140", true)]
    [InlineData("roslynator_max_line_length", "long", false)]
    [InlineData("roslynator_configure_await", "True", true)]
    [InlineData("roslynator_configure_await", "yes", false)]
    [InlineData("roslynator_empty_string_style", "field", true)]
    [InlineData("roslynator_empty_string_style", "yes", false)]
    public static void IsValidValue(string key, string value, bool expected)
    {
        Assert.Equal(expected, RoslynatorRules.IsValidValue(RoslynatorRules.Options[key], value));
    }

    [Fact]
    public static async Task OptionInMoreSections_RuleIsEnabledForAllFiles()
    {
        const string config = "[*.cs]\nroslynator_empty_string_style = literal\n[sub/**.cs]\nroslynator_empty_string_style = field\n";

        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [(".editorconfig", config)],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1078", false));

        Assert.Equal(1, Assert.Single(issues).LineIndex);
    }

    [Fact]
    public static async Task OptionInDisjointSections_RuleIsEnabledInEachOfThem()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [(".editorconfig", "[a/*.cs]\nroslynator_empty_string_style = literal\n[b/*.cs]\nroslynator_empty_string_style = field\n")],
            ["a/A.cs", "b/B.cs"],
            noWarn: null,
            ("RCS1078", false));

        Assert.Equal([1, 3], issues.Select(f => f.LineIndex));
        Assert.All(issues, f => Assert.Equal("RCS1078", Assert.Single(f.Edits).EnabledRuleId));
    }

    [Fact]
    public static async Task OptionInNestedRootFile_RuleIsEnabledInBothFiles()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [
                (".editorconfig", "[*.cs]\nroslynator_empty_string_style = literal"),
                ("sub/.editorconfig", "root = true\n[*.cs]\nroslynator_empty_string_style = field"),
            ],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1078", false));

        Assert.Equal([GetPath(".editorconfig"), GetPath("sub/.editorconfig")], issues.Select(f => f.FilePath));
    }

    [Theory]
    [InlineData("roslynator_empty_string_style = literal", true)]
    [InlineData("[*.vb]\nroslynator_empty_string_style = literal", false)]
    public static async Task OptionThatIsNotAppliedToAnyFile_RuleIsNotEnabled(string config, bool isOutsideSection)
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync([(".editorconfig", config)], ["A.cs"], noWarn: null, ("RCS1078", false));

        Assert.All(issues, f => Assert.Empty(f.Edits));
        Assert.Equal(isOutsideSection, issues.Any(f => f.Kind == RuleIssueKind.EntryOutsideSection));
        Assert.Contains(issues, f => f.Kind == RuleIssueKind.UndecidedRule);
    }

    [Fact]
    public static async Task TabLength_DoesNotEnableRule()
    {
        Assert.Equal(RuleIssueKind.UndecidedRule, Assert.Single(await AuditAsync("roslynator_tab_length = 4", ("RCS0056", false))).Kind);
    }

    [Fact]
    public static async Task FileOutsideRepository_IsNotChanged()
    {
        RuleIssue issue = Assert.Single(await AuditAsync(
            [("../.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS0004.severity = none")],
            ["A.cs"],
            noWarn: null,
            ("RCS1001", true)));

        Assert.Equal(RuleIssueKind.RuleWithoutAnalyzer, issue.Kind);
        Assert.Empty(issue.Edits);
    }

    [Fact]
    public static async Task RuleNewerThanTool_IsUnknown()
    {
        RulesConfiguration configuration = await CreateConfigurationAsync([(".editorconfig", "root = true")], ["A.cs"], null, ("RCS1999", true));

        Assert.Equal(["RCS1999"], configuration.UnknownRules);
    }

    [Theory]
    [InlineData("A/A.csproj", true)]
    [InlineData("A/A.csproj;B/B.csproj", false)]
    [InlineData("A/A.csproj;B/B.vbproj", false)]
    [InlineData("A/A.csproj;A/obj/B.csproj;.hidden/B.csproj", true)]
    [InlineData("A/A.csproj;B/B.csproj;B/.git", true)]
    public static async Task FileUsedByProjectThatIsNotAudited_IsNotChanged(string files, bool isFixable)
    {
        ImmutableArray<RuleIssue> issues = await AuditSharedConfigAsync(files);

        AssertSharedConfig(issues, isFixable);
    }

    [Fact]
    public static async Task FileNotAppliedToNestedRoot_IsChanged()
    {
        AssertSharedConfig(await AuditSharedConfigAsync("A/A.csproj;B/B.csproj;B/.editorconfig"), isFixable: true);
    }

    [Fact]
    public static async Task ProjectThatIsNotRestored_FileIsNotChanged()
    {
        AssertSharedConfig(await AuditSharedConfigAsync("A/A.csproj", isComplete: false), isFixable: false);
    }

    [Fact]
    public static async Task SourceFilesExcluded_RuleIsNotEnabled()
    {
        ImmutableArray<RuleIssue> issues = await AuditSharedConfigAsync(
            "A/A.csproj",
            fileSystemFilter: FileSystemFilter.CreateOrDefault([], ["**/B.cs"]));

        RuleIssue issue = Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption);
        Assert.Empty(issue.Edits);
        Assert.NotNull(issue.Restriction);

        // Removed rule does not depend on source files.
        Assert.Single(Assert.Single(issues, f => f.Kind == RuleIssueKind.RuleWithoutAnalyzer).Edits);
    }

    [Theory]
    [InlineData("[sub/*.cs]\ndotnet_diagnostic.RCS1078.severity = none\n[*.cs]\nroslynator_empty_string_style = literal", false)]
    [InlineData("[*.cs]\nroslynator_empty_string_style = literal\n[sub/*.cs]\ndotnet_diagnostic.RCS1078.severity = none", true)]
    public static async Task RuleDisabledForSomeFiles_IsNotOverridden(string config, bool isFixable)
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            [(".editorconfig", config)],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1078", false));

        RuleIssue issue = Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption);
        Assert.Equal(isFixable, issue.Edits.Any());
        Assert.Equal(!isFixable, issue.Message.Contains("override"));
    }

    [Fact]
    public static async Task RuleDisabledInNestedFile_RuleIsEnabledInParentFile()
    {
        RuleIssue issue = Assert.Single(await AuditAsync(
            [
                (".editorconfig", "[*.cs]\nroslynator_empty_string_style = literal"),
                ("sub/.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS1078.severity = none"),
            ],
            ["A.cs", "sub/B.cs"],
            noWarn: null,
            ("RCS1078", false)));

        Assert.Equal("RCS1078", Assert.Single(issue.Edits).EnabledRuleId);
    }

    [Theory]
    [InlineData("dotnet_diagnostic.RCS1001.severity = error\ndotnet_diagnostic.RCS1001.severity = unknown", RuleIssueKind.InvalidSeverity)]
    [InlineData("roslynator_empty_string_style = literal\nroslynator_empty_string_style = unknown", RuleIssueKind.InvalidOptionValue)]
    public static async Task DuplicateKeyWithInvalidValue_ValidValueIsPreserved(string config, object kind)
    {
        RuleIssue issue = Assert.Single(await AuditAsync(config, ("RCS1001", true)));

        Assert.Equal((RuleIssueKind)kind, issue.Kind);
        Assert.Equal(2, issue.LineIndex);
        Assert.Empty(issue.Edits);
    }

    [Theory]
    [InlineData("")]
    [InlineData("dotnet_analyzer_diagnostic.severity = warning")]
    public static async Task RequiredOptionOfRuleEnabledByDefault_IsUndecided(string config)
    {
        RuleIssue issue = Assert.Single(await AuditAsync(config, ("RCS1254", true)));

        Assert.Equal((RuleIssueKind.UndecidedOption, "RCS1254"), (issue.Kind, issue.RuleId));
        Assert.True(issue.IsUndecided);
    }

    [Fact]
    public static async Task OptionalOptionOfRuleThatRequiresAnotherOption_RuleIsNotEnabled()
    {
        ImmutableArray<RuleIssue> issues = await AuditAsync(
            "roslynator_use_var_instead_of_implicit_object_creation = true",
            ("RCS1250", false));

        Assert.Empty(Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption).Edits);
        Assert.Contains(issues, f => f.Kind == RuleIssueKind.UndecidedRule);
    }

    [Theory]
    [InlineData("A/A.csproj", null, true)]
    [InlineData("A/A.csproj;B/B.csproj", null, false)]
    [InlineData("A/A.csproj", "**/B.cs", false)]
    public static async Task FileWithOtherUsages_OptionIsNotAdded(string files, string exclude, bool isFixable)
    {
        ImmutableArray<RuleIssue> issues = await AuditSharedConfigAsync(
            files,
            fileSystemFilter: (exclude is not null) ? FileSystemFilter.CreateOrDefault([], [exclude]) : null,
            getIssues: configuration =>
            {
                var issue = new RuleIssue(RuleIssueKind.MissingRequiredOption, "RCS1078", "")
                {
                    Edits = ImmutableArray.Create(ConfigFileEdit.AddEntry(Assert.Single(configuration.Files).Path, "*.cs", "roslynator_empty_string_style", "literal")),
                };

                return [RulesAuditor.RemoveForbiddenEdits(issue, configuration)];
            });

        RuleIssue issue = Assert.Single(issues);
        Assert.Equal(isFixable, issue.Edits.Any());
        Assert.Equal(!isFixable, issue.Restriction is not null);
    }

    [Fact]
    public static async Task LinkedFileOutsideProjectDirectory_IsNotIgnored()
    {
        ImmutableArray<RuleIssue> issues = await AuditSharedConfigAsync("A/A.csproj", linkedFile: "Shared/S.cs");

        RuleIssue issue = Assert.Single(issues, f => f.Kind == RuleIssueKind.IneffectiveOption);
        Assert.Empty(issue.Edits);
        Assert.Contains("override", issue.Message);
    }

    // Creates files on a disk because projects that are not audited are searched there.
    private static async Task<ImmutableArray<RuleIssue>> AuditSharedConfigAsync(
        string files,
        bool isComplete = true,
        FileSystemFilter fileSystemFilter = null,
        string linkedFile = null,
        Func<RulesConfiguration, ImmutableArray<RuleIssue>> getIssues = null)
    {
        string root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            Directory.CreateDirectory(Path.Combine(root, ".git"));

            if (fileSystemFilter is not null)
                fileSystemFilter.RootDirectoryPath = root;

            foreach (string file in files.Split(';'))
            {
                string path = Path.GetFullPath(Path.Combine(root, file));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, (Path.GetFileName(path) == ".editorconfig") ? "root = true" : "");
            }

            string linkedFileConfig = (linkedFile is not null) ? $"[{linkedFile}]\ndotnet_diagnostic.RCS1078.severity = none\n" : "";

            RulesConfiguration configuration = await CreateConfigurationAsync(
                root,
                [(".editorconfig", linkedFileConfig + "[*.cs]\nroslynator_empty_string_style = literal\ndotnet_diagnostic.RCS0004.severity = none\nindent_size = 4\ndotnet_diagnostic.RCS1001.severity = none\ndotnet_diagnostic.RCS1001.severity = error")],
                (linkedFile is not null) ? ["A/A.cs", linkedFile] : ["A/A.cs", "A/B.cs"],
                [("RCS1078", false), ("RCS1001", true)],
                projectPath: "A/A.csproj",
                isComplete: isComplete,
                fileSystemFilter: fileSystemFilter);

            return getIssues?.Invoke(configuration) ?? await new RulesAuditor(configuration).GetIssuesAsync();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void AssertSharedConfig(ImmutableArray<RuleIssue> issues, bool isFixable)
    {
        Assert.Equal(
            [RuleIssueKind.RuleWithoutAnalyzer, RuleIssueKind.DuplicateKey, RuleIssueKind.IneffectiveOption],
            issues.Select(f => f.Kind));

        // Overridden line can be always removed.
        Assert.Equal([isFixable, true, isFixable], issues.Select(f => f.Edits.Any()));
        Assert.Equal([!isFixable, false, !isFixable], issues.Select(f => f.Restriction is not null));
    }

    private static string Fix(string config, IEnumerable<RuleIssue> issues)
    {
        const string header = "[*.cs]\n";

        return ConfigFile.Parse("", header + config).ApplyEdits(issues.SelectMany(f => f.Edits)).Substring(header.Length);
    }

    private static Task<ImmutableArray<RuleIssue>> AuditAsync(string config, params (string, bool)[] rules)
    {
        return AuditAsync([(".editorconfig", "[*.cs]\n" + config)], ["A.cs"], noWarn: null, rules);
    }

    private static async Task<ImmutableArray<RuleIssue>> AuditAsync(
        (string Path, string Text)[] configFiles,
        string[] sourceFiles,
        string noWarn,
        params (string, bool)[] rules)
    {
        return await new RulesAuditor(await CreateConfigurationAsync(configFiles, sourceFiles, noWarn, rules)).GetIssuesAsync();
    }

    private static async Task<RulesConfiguration> CreateConfigurationAsync(
        (string Path, string Text)[] configFiles,
        string[] sourceFiles,
        string noWarn,
        params (string Id, bool IsEnabledByDefault)[] rules)
    {
        return await CreateConfigurationAsync(Root, configFiles, sourceFiles, rules, noWarn);
    }

    private static async Task<RulesConfiguration> CreateConfigurationAsync(
        string root,
        (string Path, string Text)[] configFiles,
        string[] sourceFiles,
        (string Id, bool IsEnabledByDefault)[] rules,
        string noWarn = null,
        string projectPath = "A.csproj",
        bool isComplete = true,
        FileSystemFilter fileSystemFilter = null)
    {
        using var workspace = new AdhocWorkspace();

        Project project = CreateProject(workspace, configFiles, sourceFiles.Select(f => (f, "class C { }")), noWarn, root, projectPath);

        var configuration = new RulesConfiguration(Path.GetDirectoryName(GetPath(projectPath, root)), fileSystemFilter);

        await configuration.AddProjectAsync(
            project,
            rules.Select(f => new DiagnosticDescriptor(f.Id, f.Id, f.Id, "Roslynator", DiagnosticSeverity.Info, f.IsEnabledByDefault)),
            isComplete);

        return configuration;
    }
}
