// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CommandLine.Rules;
using Xunit;
using static Roslynator.CommandLine.Tests.RulesTestHelpers;

namespace Roslynator.CommandLine.Tests;

public static class RulesConfiguratorTests
{
    private const string EmptyClass = "class C { }";

    [Theory]
    [InlineData(0, 10, true)]
    [InlineData(1, 10, true)]
    [InlineData(2, 10, false)]
    [InlineData(2, 19, false)]
    [InlineData(0, 0, false)]
    public static void IsPrevailing(int findingCount, int totalCount, bool expected)
    {
        Assert.Equal(expected, OptionValueFindings.IsPrevailing(findingCount, totalCount));
    }

    [Fact]
    public static async Task OptionValuePrevails_RuleIsEnabledWithValue()
    {
        const string config = "[*.cs]\nindent_size = 4\n";

        ImmutableArray<RuleDecision> decisions = await DecideAsync(config, GetStrings(literalCount: 9, fieldCount: 1), ["RCS1078"]);

        RuleDecision decision = Assert.Single(decisions);
        Assert.Equal((RuleDecisionKind.Enabled, "roslynator_empty_string_style", "literal", 1), (decision.Kind, decision.OptionKey, decision.OptionValue, decision.FindingCount));

        Assert.Equal(
            config + "roslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = warning\n",
            ConfigFile.Parse("", config).ApplyEdits(RulesConfigurator.GetEdits(decisions, "", "*.cs", "warning")));
    }

    [Theory]
    [InlineData(false, RuleDecisionKind.NoPrevailingValue, null)]
    [InlineData(true, RuleDecisionKind.Enabled, "literal")]
    public static async Task OptionValueDoesNotPrevail(bool all, object kind, string value)
    {
        RuleDecision decision = Assert.Single(await DecideAsync("", GetStrings(literalCount: 8, fieldCount: 2), ["RCS1078"], GetMode(all)));

        Assert.Equal((kind, value), ((object)decision.Kind, decision.OptionValue));
        Assert.Equal([("field", 8), ("literal", 2)], decision.ValueCounts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public static async Task NoOccurrence_RuleIsNotEnabled(bool all)
    {
        Assert.Equal(RuleDecisionKind.NoOccurrence, Assert.Single(await DecideAsync("", EmptyClass, ["RCS1078"], GetMode(all))).Kind);
    }

    [Fact]
    public static async Task OptionIsAlreadySet_ValueIsNotChanged()
    {
        const string config = "[*.cs]\nroslynator_empty_string_style = field";

        RuleDecision decision = Assert.Single(await DecideAsync(config, GetStrings(literalCount: 10, fieldCount: 0), ["RCS1078"]));
        Assert.Equal((RuleDecisionKind.HasFindings, 10), (decision.Kind, decision.FindingCount));

        decision = Assert.Single(await DecideAsync(config, GetStrings(literalCount: 0, fieldCount: 10), ["RCS1078"]));
        Assert.Equal((RuleDecisionKind.Enabled, null), (decision.Kind, decision.OptionKey));
    }

    [Fact]
    public static async Task RuleWithoutOption()
    {
        const string source = "class C { void M(bool a) { if (a) { M(a); } } }";

        Assert.Equal((RuleDecisionKind.HasFindings, 1), await GetResultAsync(source, RulesConfigureMode.Suggest));
        Assert.Equal((RuleDecisionKind.Enabled, 1), await GetResultAsync(source, RulesConfigureMode.All));
        Assert.Equal((RuleDecisionKind.Enabled, 0), await GetResultAsync(EmptyClass, RulesConfigureMode.Suggest));

        static async Task<(RuleDecisionKind, int)> GetResultAsync(string source, RulesConfigureMode mode)
        {
            RuleDecision decision = Assert.Single(await DecideAsync("", source, ["RCS1002"], mode));

            return (decision.Kind, decision.FindingCount);
        }
    }

    [Theory]
    [InlineData(null, RuleDecisionKind.HasFindings)]
    [InlineData(0, RuleDecisionKind.HasFindings)]
    [InlineData(1, RuleDecisionKind.HasFindings)]
    [InlineData(2, RuleDecisionKind.Enabled)]
    [InlineData(3, RuleDecisionKind.Enabled)]
    public static async Task MaxDiagnostics_LimitAppliesToEachRule(int? maxDiagnostics, object kind)
    {
        const string source = "using A = System.String; using B = System.Object; class C { void M(bool a) { if (a) { M(a); } if (a) { M(a); } } }";

        ImmutableArray<RuleDecision> decisions = (maxDiagnostics is not null)
            ? await DecideAsync("", source, ["RCS1002", "RCS1056"], maxDiagnostics: maxDiagnostics.Value)
            : await DecideAsync("", source, ["RCS1002", "RCS1056"]);

        Assert.Equal([("RCS1002", kind, 2), ("RCS1056", kind, 2)], decisions.Select(f => (f.Id, (object)f.Kind, f.FindingCount)));
    }

    [Theory]
    [InlineData(9, 1, 0, RuleDecisionKind.Enabled)]
    [InlineData(18, 2, 1, RuleDecisionKind.Enabled)]
    [InlineData(8, 2, 10, RuleDecisionKind.NoPrevailingValue)]
    [InlineData(0, 0, 10, RuleDecisionKind.NoOccurrence)]
    public static async Task MaxDiagnostics_SelectionOfOptionValueIsNotAffected(int literalCount, int fieldCount, int maxDiagnostics, object kind)
    {
        RuleDecision decision = Assert.Single(await DecideAsync("", GetStrings(literalCount, fieldCount), ["RCS1078"], maxDiagnostics: maxDiagnostics));

        Assert.Equal(kind, decision.Kind);
    }

    [Theory]
    [InlineData(2, RuleDecisionKind.HasFindings)]
    [InlineData(3, RuleDecisionKind.Enabled)]
    public static async Task MaxDiagnostics_OptionIsSetForSomeFiles_LimitAppliesToTheseFiles(int maxDiagnostics, object kind)
    {
        RuleDecision decision = Assert.Single(await DecideAsync(
            [(".editorconfig", "[sub/**.cs]\nroslynator_empty_string_style = field")],
            [("A.cs", GetStrings(literalCount: 9, fieldCount: 1)), ("sub/B.cs", GetStrings(literalCount: 3, fieldCount: 0).Replace("class C", "class B"))],
            ["RCS1078"],
            maxDiagnostics: maxDiagnostics));

        Assert.Equal((kind, "literal", 4), ((object)decision.Kind, decision.OptionValue, decision.FindingCount));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("suggestion")]
    public static async Task ConfiguredRule_IsIgnored(string severity)
    {
        Assert.Empty(await DecideAsync($"[*.cs]\ndotnet_diagnostic.RCS1002.severity = {severity}", EmptyClass, ["RCS1002"], RulesConfigureMode.All));
    }

    [Fact]
    public static async Task RuleConfiguredInDirectory_FindingsInDirectoryAreIgnored()
    {
        RuleDecision decision = Assert.Single(await DecideAsync(
            [("sub/.editorconfig", "[*.cs]\ndotnet_diagnostic.RCS1002.severity = none")],
            [("A.cs", EmptyClass), ("sub/B.cs", "class B { void M(bool a) { if (a) { M(a); } } }")],
            ["RCS1002"]));

        Assert.Equal((RuleDecisionKind.Enabled, 0), (decision.Kind, decision.FindingCount));
    }

    [Fact]
    public static async Task RuleEnabledByDefault_MissingOptionIsAdded()
    {
        const string source = "[System.Flags] enum E { None = 0, A = 1, B = 2, C = 4, D = 8 }";

        RuleDecision decision = Assert.Single(await DecideAsync("", source, ["RCS1254"]));

        Assert.Equal((RuleDecisionKind.Enabled, "decimal_number"), (decision.Kind, decision.OptionValue));
    }

    [Fact]
    public static async Task ConflictingRules_NoCode_NoneIsEnabled()
    {
        ImmutableArray<RuleDecision> decisions = await DecideAsync("", EmptyClass, ["RCS1002", "RCS1004", "RCS1007", "RCS1126"]);

        Assert.All(decisions, f => Assert.Equal(RuleDecisionKind.Conflict, f.Kind));
        Assert.Equal(4, decisions.Length);
    }

    [Theory]
    [InlineData("if (a) { M(a); }", "RCS1007")]
    [InlineData("if (a) M(a);", "RCS1002")]
    public static async Task ConflictingRules_RuleWithLessFindingsIsEnabled(string statement, string expectedId)
    {
        foreach (RulesConfigureMode mode in new[] { RulesConfigureMode.Suggest, RulesConfigureMode.All })
        {
            ImmutableArray<RuleDecision> decisions = await DecideAsync("", $"class C {{ void M(bool a) {{ {statement} }} }}", ["RCS1002", "RCS1007"], mode);

            Assert.Equal(expectedId, Assert.Single(decisions, f => f.Kind == RuleDecisionKind.Enabled).Id);
        }
    }

    [Theory]
    [InlineData("if (a) { M(a); }", RuleDecisionKind.Conflict, RuleDecisionKind.Enabled)]
    [InlineData("if (a) M(a);", RuleDecisionKind.Enabled, RuleDecisionKind.Conflict)]
    [InlineData("if (a) { M(a); } if (a) { M(a); } if (a) M(a);", RuleDecisionKind.Conflict, RuleDecisionKind.Enabled)]
    [InlineData("if (a) { M(a); } if (a) M(a); if (a) M(a);", RuleDecisionKind.Enabled, RuleDecisionKind.Conflict)]
    [InlineData("if (a) { M(a); } if (a) M(a);", RuleDecisionKind.Conflict, RuleDecisionKind.Conflict)]
    public static async Task MaxDiagnostics_ConflictingRules_RuleWithLessFindingsTakesPrecedence(string statements, object kind1, object kind2)
    {
        ImmutableArray<RuleDecision> decisions = await DecideAsync("", $"class C {{ void M(bool a) {{ {statements} }} }}", ["RCS1002", "RCS1007"], maxDiagnostics: 10);

        Assert.Equal([("RCS1002", kind1), ("RCS1007", kind2)], decisions.Select(f => (f.Id, (object)f.Kind)));
    }

    [Theory]
    [InlineData(0, new string[0])]
    [InlineData(1, new[] { "RCS1002" })]
    [InlineData(2, new[] { "RCS1002" })]
    [InlineData(3, new[] { "RCS1002", "RCS1004" })]
    [InlineData(10, new[] { "RCS1002", "RCS1004" })]
    public static async Task MaxDiagnostics_ConflictingRules_HigherLimitDoesNotRejectRule(int maxDiagnostics, string[] expectedIds)
    {
        // RCS1002: 1, RCS1007: 2, RCS1004: 3. RCS1007 contradicts both other rules.
        string statements = "if (a) { M(a); } if (a) M(a); if (a) M(a); " + string.Concat(Enumerable.Repeat("if (a) { M(a); } else { M(a); } ", 3));

        ImmutableArray<RuleDecision> decisions = await DecideAsync("", $"class C {{ void M(bool a) {{ {statements} }} }}", ["RCS1002", "RCS1004", "RCS1007"], maxDiagnostics: maxDiagnostics);

        Assert.Equal([("RCS1002", 1), ("RCS1004", 3), ("RCS1007", 2)], decisions.Select(f => (f.Id, f.FindingCount)));
        Assert.Equal(expectedIds, decisions.Where(f => f.Kind == RuleDecisionKind.Enabled).Select(f => f.Id));
    }

    [Theory]
    [InlineData("RCS1111", "RCS1031", "")]
    [InlineData("RCS1007", "RCS1002", "[*.cs]\ndotnet_diagnostic.RCS1002.severity = silent")]
    public static async Task ConflictWithEnabledRule_RuleIsNotEnabled(string id, string enabledId, string config)
    {
        RuleDecision decision = Assert.Single(await DecideAsync(config, EmptyClass, [id, enabledId], RulesConfigureMode.All));

        Assert.Equal((id, RuleDecisionKind.Conflict, enabledId), (decision.Id, decision.Kind, decision.ConflictingRuleId));
    }

    [Fact]
    public static async Task LineEndingRules_AreNotEnabled()
    {
        ImmutableArray<RuleDecision> decisions = await DecideAsync("", EmptyClass, ["RCS0044", "RCS0045"], RulesConfigureMode.All);

        Assert.Equal([RuleDecisionKind.LineEnding, RuleDecisionKind.LineEnding], decisions.Select(f => f.Kind));
    }

    [Theory]
    [InlineData("[sub/**.cs]\ndotnet_diagnostic.RCS1002.severity = none\n\n[*.cs]\nindent_size = 4\n", true)]
    [InlineData("[*.cs]\nindent_size = 4\n\n[sub/**.cs]\ndotnet_diagnostic.RCS1002.severity = none\n", false)]
    [InlineData("[sub/**.cs]\ndotnet_diagnostic.RCS1002.severity = none\n", false)]
    [InlineData("[*.cs]\nindent_size = 4\n\n[sub/**.cs]\ndotnet_analyzer_diagnostic.severity = none\n", true)]
    [InlineData("[*.cs]\nindent_size = 4\n", true, "is_global = true\n[{0}]\ndotnet_diagnostic.RCS1002.severity = none")]
    public static async Task ExistingSeverityIsNotOverridden(string config, bool isRejected, string globalConfig = "is_global = true")
    {
        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, [(".editorconfig", config), (".globalconfig", string.Format(globalConfig, GetPath("sub/B.cs").Replace('\\', '/')))], [("A.cs", EmptyClass), ("sub/B.cs", "class B { }")]);
        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1002"]);
        var configurator = new RulesConfigurator(configuration, CreateRunner(project, configuration), RulesConfigureMode.Suggest);
        ImmutableArray<RuleDecision> decisions = await configurator.DecideAsync();

        string path = Assert.Single(configuration.FindCommonConfigFiles());
        Assert.Equal(GetPath(".editorconfig"), path);

        ImmutableArray<ConfigFileEdit> edits = RulesConfigurator.GetEdits(decisions, path, configuration.GetCommonSection(path), "warning");
        decisions = await configurator.RejectOverridesAsync(decisions, [project], edits);

        Assert.Equal((isRejected) ? RuleDecisionKind.OverridesConfiguration : RuleDecisionKind.Enabled, Assert.Single(decisions).Kind);
    }

    [Theory]
    [InlineData("warning", false)]
    [InlineData("none", true)]
    public static async Task OptionIsMissingInConfiguredDirectory(string severity, bool isEnabled)
    {
        using var workspace = new AdhocWorkspace();

        Project project = CreateProject(
            workspace,
            [(".editorconfig", "[*.cs]\nindent_size = 4"), ("sub/.editorconfig", $"[*.cs]\ndotnet_diagnostic.RCS1078.severity = {severity}")],
            [("A.cs", "class C { string F = \"\"; }"), ("sub/B.cs", "class B { string F = string.Empty; }")]);

        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1078"]);
        var configurator = new RulesConfigurator(configuration, CreateRunner(project, configuration), RulesConfigureMode.Suggest);

        RuleDecision decision = Assert.Single(await configurator.DecideAsync());

        Assert.Equal((isEnabled) ? RuleDecisionKind.Enabled : RuleDecisionKind.InvalidEntry, decision.Kind);
    }

    [Fact]
    public static async Task NestedRootFile_ThereIsNoCommonFile()
    {
        using var workspace = new AdhocWorkspace();

        Project project = CreateProject(
            workspace,
            [(".editorconfig", "[*.cs]\nindent_size = 4"), ("sub/.editorconfig", "root = true\n[*.cs]\nindent_size = 4")],
            [("A.cs", EmptyClass), ("sub/B.cs", "class B { }")]);

        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1002"]);

        Assert.Empty(configuration.FindCommonConfigFiles());
    }

    [Fact]
    public static async Task UnknownRuleAndFailedAnalyzer_AreNotEnabled()
    {
        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, [], [("A.cs", EmptyClass)]);
        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1208", "RCS1999"], useTestAnalyzers: true);
        var runner = new RuleTrialRunner([project], configuration, ids => CreateAnalyzerLoader(ids, useTestAnalyzers: true));

        RuleDecision decision = Assert.Single(await new RulesConfigurator(configuration, runner, RulesConfigureMode.All).DecideAsync());

        Assert.Equal(("RCS1208", RuleDecisionKind.AnalyzerFailed), (decision.Id, decision.Kind));
        Assert.Equal(["RCS1999"], configuration.UnknownRules);
    }

    [Theory]
    [InlineData(true, "sub/A.cs", RuleDecisionKind.Enabled)]
    [InlineData(false, "sub/A.cs", RuleDecisionKind.InvalidEntry)]
    [InlineData(true, "A.cs", RuleDecisionKind.InvalidEntry)]
    public static async Task InvalidValueInParentFile_IsIgnoredIfNestedFileIsRoot(bool isRoot, string sourcePath, object kind)
    {
        using var workspace = new AdhocWorkspace();

        Project project = CreateProject(
            workspace,
            [(".editorconfig", "[*.cs]\ndotnet_diagnostic.RCS1002.severity = unknown"), ("sub/.editorconfig", ((isRoot) ? "root = true\n" : "") + "[*.cs]\nindent_size = 4")],
            [(sourcePath, EmptyClass), ("sub/B.cs", "class B { }")]);

        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1002"]);
        bool isUsed = (RuleDecisionKind)kind == RuleDecisionKind.InvalidEntry;

        Assert.Equal(kind, Assert.Single(await new RulesConfigurator(configuration, CreateRunner(project, configuration), RulesConfigureMode.Suggest).DecideAsync()).Kind);
        Assert.Equal((isUsed) ? ".editorconfig" : null, configuration.GetConfiguredFiles("RCS1002"));
        Assert.Equal(isUsed, (await new RulesAuditor(configuration).GetIssuesAsync()).Any(f => f.FilePath == GetPath(".editorconfig")));
    }

    [Fact]
    public static async Task ParentFileIsAppliedToExcludedFile_FileIsUsed()
    {
        using var workspace = new AdhocWorkspace();

        Project project = CreateProject(
            workspace,
            [(".editorconfig", "[*.cs]\nindent_size = 4"), ("sub/.editorconfig", "root = true")],
            [("A.cs", EmptyClass), ("sub/B.cs", "class B { }")]);

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([], ["**/A.cs"]);
        filter.RootDirectoryPath = Root;

        var configuration = new RulesConfiguration(Root, filter);
        await configuration.AddProjectAsync(project, CreateAnalyzerLoader(["RCS1002"]).GetAnalyzers(project).SelectMany(f => f.SupportedDiagnostics));

        Assert.Equal([GetPath("sub/B.cs")], configuration.SourceFiles);
        Assert.NotNull(configuration.FindConfigFile(GetPath(".editorconfig")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public static async Task ParentFileIsAppliedToOtherProject_FileIsUsed(bool reverse)
    {
        using var workspace = new AdhocWorkspace();
        using var workspace2 = new AdhocWorkspace();

        (string, string) parentFile = (".editorconfig", "[*.cs]\nindent_size = 4");
        Project nested = CreateProject(workspace, [parentFile, ("sub/.editorconfig", "root = true")], [("sub/B.cs", "class B { }")], projectPath: "sub/B.csproj");
        Project other = CreateProject(workspace2, [parentFile], [("other/A.cs", EmptyClass)], projectPath: "other/A.csproj");

        Assert.Null((await LoadConfigurationAsync([nested], ["RCS1002"])).FindConfigFile(GetPath(".editorconfig")));

        RulesConfiguration configuration = await LoadConfigurationAsync((reverse) ? [other, nested] : [nested, other], ["RCS1002"]);

        Assert.NotNull(configuration.FindConfigFile(GetPath(".editorconfig")));
    }

    [Theory]
    [InlineData("dotnet_diagnostic.RCS1078.severity = unknown")]
    [InlineData("roslynator_empty_string_style = unknown")]
    public static async Task InvalidValue_RuleIsNotEnabled(string entry)
    {
        RuleDecision decision = Assert.Single(await DecideAsync("[*.cs]\n" + entry, GetStrings(literalCount: 10, fieldCount: 0), ["RCS1078"]));

        Assert.Equal(RuleDecisionKind.InvalidEntry, decision.Kind);
    }

    [Theory]
    [InlineData(false, RuleDecisionKind.HasFindings)]
    [InlineData(true, RuleDecisionKind.Enabled)]
    public static async Task OptionIsSetForSomeFiles_FindingsInTheseFilesAreNotTolerated(bool all, object kind)
    {
        ImmutableArray<RuleDecision> decisions = await DecideAsync(
            [(".editorconfig", "[sub/**.cs]\nroslynator_empty_string_style = field")],
            [("A.cs", GetStrings(literalCount: 10, fieldCount: 0)), ("sub/B.cs", GetStrings(literalCount: 3, fieldCount: 0).Replace("class C", "class B"))],
            ["RCS1078"],
            GetMode(all));

        Assert.Equal((kind, 3), ((object)Assert.Single(decisions).Kind, decisions[0].FindingCount));
    }

    [Fact]
    public static async Task RuleDisabledInBulk_IsIgnored()
    {
        Assert.Empty(await DecideAsync("[*.cs]\ndotnet_analyzer_diagnostic.severity = none", EmptyClass, ["RCS1002", "RCS1254"], RulesConfigureMode.All));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("dotnet_analyzer_diagnostic.severity = error", false)]
    [InlineData("dotnet_analyzer_diagnostic.category-roslynator.severity = silent", false)]
    [InlineData("dotnet_analyzer_diagnostic.severity = none", false)]
    public static async Task BulkSeverityInDirectory_IsPreserved(string config, bool isSeverityAdded)
    {
        const string source = "[System.Flags] enum E { None = 0, A = 1, B = 2, C = 4, D = 8 }";

        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, [(".editorconfig", "[*.cs]\nindent_size = 4\n"), ("sub/.editorconfig", "[*.cs]\n" + config)], [("A.cs", source), ("sub/B.cs", source.Replace("enum E", "enum F"))]);
        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1254"]);
        var configurator = new RulesConfigurator(configuration, CreateRunner(project, configuration), RulesConfigureMode.Suggest);
        ImmutableArray<RuleDecision> decisions = await configurator.DecideAsync();
        ImmutableArray<ConfigFileEdit> edits = RulesConfigurator.GetEdits(decisions, GetPath(".editorconfig"), "*.cs", "suggestion");

        Assert.Equal(RuleDecisionKind.Enabled, Assert.Single(await configurator.RejectOverridesAsync(decisions, [project], edits)).Kind);
        Assert.Contains(edits, f => f.Key == "roslynator_enum_flag_value_style");
        Assert.Equal(isSeverityAdded, edits.Any(f => f.RuleId is not null));

        // Severity would override the one that is set for all rules.
        ILookup<string, string> overrides = await ProjectConfigEditor.FindOverridesAsync(
            [project],
            configuration,
            [ConfigFileEdit.AddSeverity(GetPath(".editorconfig"), "*.cs", "RCS1254", "suggestion")]);

        Assert.Equal(!isSeverityAdded, overrides.Contains("RCS1254"));
    }

    [Theory]
    [InlineData("[A.cs]\ndotnet_diagnostic.RCS1001.severity = none\n", "*.cs")]
    [InlineData("[*A.cs]\ndotnet_diagnostic.RCS1001.severity = none\n", "*.cs")]
    [InlineData("[*.{cs,vb}]\ndotnet_diagnostic.RCS1001.severity = none\n", "*.{cs,vb}")]
    [InlineData("[*]\ndotnet_diagnostic.RCS1001.severity = none\n", "*")]
    [InlineData("[*]\nindent_size = 4\n", "*.cs")]
    public static async Task CommonSection_IsNotLimitedToSpecificFiles(string config, string expected)
    {
        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, [(".editorconfig", config)], [("A.cs", EmptyClass)]);
        RulesConfiguration configuration = await LoadConfigurationAsync([project], ["RCS1002"]);

        Assert.Equal(expected, configuration.GetCommonSection(GetPath(".editorconfig")));
    }

    [Theory]
    [InlineData("[sub/**.cs]\nroslynator_empty_string_style = field\n[*.cs]\ndotnet_diagnostic.RCS1078.severity = warning\n", false)]
    [InlineData("[*.cs]\ndotnet_diagnostic.RCS1078.severity = warning\n[sub/**.cs]\nroslynator_empty_string_style = field\n", true)]
    public static async Task Audit_MissingOption_ExistingOptionIsNotOverridden(string config, bool isFixed)
    {
        await VerifyFixAsync(
            config,
            GetStrings(literalCount: 10, fieldCount: 0),
            ["RCS1078"],
            (isFixed) ? config.Replace("[*.cs]\n", "[*.cs]\nroslynator_empty_string_style = literal\n") : null,
            otherSource: "class B { }");
    }

    [Fact]
    public static async Task Audit_Conflict_RuleIsNotDisabledInOtherFiles()
    {
        await VerifyFixAsync(
            "[*.cs]\ndotnet_diagnostic.RCS1002.severity = warning\ndotnet_diagnostic.RCS1007.severity = warning\n[sub/**.cs]\ndotnet_diagnostic.RCS1007.severity = none\n",
            "class C { void M(bool a) { if (a) { M(a); } } }",
            ["RCS1002", "RCS1007"],
            null,
            otherSource: "class B { }");
    }

    [Theory]
    [InlineData("root = true\n[*.cs]\ndotnet_diagnostic.RCS1078.severity = warning # comment\n", 10, 0, "root = true\n[*.cs]\nroslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = warning # comment\n")]
    [InlineData("[*.cs]\ndotnet_diagnostic.RCS1078.severity = warning\n", 5, 5, null)]
    [InlineData("[*.cs]\ndotnet_diagnostic.RCS1078.severity = warning\n", 0, 0, null)]
    public static async Task Audit_MissingRequiredOption(string config, int literalCount, int fieldCount, string expected)
    {
        await VerifyFixAsync(config, GetStrings(literalCount, fieldCount), ["RCS1078"], expected);
    }

    [Theory]
    [InlineData(
        "[*.cs]\ndotnet_diagnostic.RCS1002.severity = warning # comment\ndotnet_diagnostic.RCS1007.severity = warning\n",
        "if (a) { M(a); }",
        "[*.cs]\ndotnet_diagnostic.RCS1002.severity = none # comment\ndotnet_diagnostic.RCS1007.severity = warning\n")]
    [InlineData("[*.cs]\ndotnet_diagnostic.RCS1002.severity = warning\ndotnet_diagnostic.RCS1007.severity = warning\n", "if (a) M(a); if (a) { M(a); }", null)]
    [InlineData("[*.cs]\ndotnet_diagnostic.RCS1002.severity = warning\ndotnet_diagnostic.RCS1007.severity = warning\n", "", null)]
    public static async Task Audit_ConflictingRules(string config, string statement, string expected)
    {
        await VerifyFixAsync(config, $"class C {{ void M(bool a) {{ {statement} }} }}", ["RCS1002", "RCS1007"], expected);
    }

    [Fact]
    public static async Task Audit_ConflictWithRuleEnabledByDefault()
    {
        await VerifyFixAsync(
            "[*.cs]\ndotnet_diagnostic.RCS1111.severity = warning\n",
            "class C { void M(int a) { switch (a) { case 1: { M(1); M(2); break; } } } }",
            ["RCS1031", "RCS1111"],
            "[*.cs]\ndotnet_diagnostic.RCS1031.severity = none\ndotnet_diagnostic.RCS1111.severity = warning\n");
    }

    [Fact]
    public static async Task Audit_IssueThatDoesNotRequireAnalysis_IsPreserved()
    {
        await VerifyFixAsync(
            "[*.cs]\ndotnet_diagnostic.RCS0004.severity = none\ndotnet_diagnostic.RCS1078.severity = warning\n",
            GetStrings(literalCount: 10, fieldCount: 0),
            ["RCS1078"],
            "[*.cs]\nroslynator_empty_string_style = literal\ndotnet_diagnostic.RCS1078.severity = warning\n");
    }

    [Fact]
    public static async Task Audit_RuleConfiguredInProject_IsNotFixed()
    {
        const string config = "[*.cs]\ndotnet_diagnostic.RCS1002.severity = warning\n";

        await VerifyFixAsync(config, "class C { void M(bool a) { if (a) { M(a); } } }", ["RCS1002", "RCS1007"], null, projectRuleIds: ["RCS1002", "RCS1007"]);
    }

    private static async Task VerifyFixAsync(string config, string source, string[] ruleIds, string expected, string otherSource = null, params string[] projectRuleIds)
    {
        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, [(".editorconfig", config)], (otherSource is not null) ? [("A.cs", source), ("sub/B.cs", otherSource)] : [("A.cs", source)]);

        // Same as 'WarningsAsErrors' in a project file
        project = project.WithCompilationOptions(project.CompilationOptions.WithSpecificDiagnosticOptions(projectRuleIds.ToDictionary(f => f, _ => ReportDiagnostic.Error)));

        RulesConfiguration configuration = await LoadConfigurationAsync([project], ruleIds);

        var resolver = new RuleIssueResolver(
            configuration,
            CreateRunner(project, configuration),
            [project],
            projects => LoadConfigurationAsync(projects, ruleIds));

        ImmutableArray<RuleIssue> issues = await new RulesAuditor(configuration).GetIssuesAsync();
        Assert.Contains(issues, f => RuleIssueResolver.RequiresAnalysis(f));

        issues = await resolver.ResolveAsync(issues);

        Assert.Equal(expected is null, issues.Any(f => RuleIssueResolver.RequiresAnalysis(f)));
        Assert.Equal(expected ?? config, ConfigFile.Parse("", config).ApplyEdits(issues.SelectMany(f => f.Edits)));
    }

    private static string GetStrings(int literalCount, int fieldCount)
    {
        return $"class C {{ void M(string s) {{ {string.Concat(Enumerable.Repeat("M(\"\"); ", literalCount))}{string.Concat(Enumerable.Repeat("M(string.Empty); ", fieldCount))} }} }}";
    }

    private static RulesConfigureMode GetMode(bool all) => (all) ? RulesConfigureMode.All : RulesConfigureMode.Suggest;

    private static RuleTrialRunner CreateRunner(Project project, RulesConfiguration configuration)
    {
        return new([project], configuration, ids => CreateAnalyzerLoader(ids));
    }

    private static Task<ImmutableArray<RuleDecision>> DecideAsync(string config, string source, string[] ruleIds, RulesConfigureMode mode = default, int maxDiagnostics = 0)
    {
        return DecideAsync([(".editorconfig", config)], [("A.cs", source)], ruleIds, mode, maxDiagnostics);
    }

    private static async Task<ImmutableArray<RuleDecision>> DecideAsync(
        (string, string)[] configFiles,
        (string, string)[] sourceFiles,
        string[] ruleIds,
        RulesConfigureMode mode = default,
        int maxDiagnostics = 0)
    {
        using var workspace = new AdhocWorkspace();
        Project project = CreateProject(workspace, configFiles, sourceFiles);
        RulesConfiguration configuration = await LoadConfigurationAsync([project], ruleIds);

        return await new RulesConfigurator(configuration, CreateRunner(project, configuration), mode, maxDiagnostics).DecideAsync();
    }
}
