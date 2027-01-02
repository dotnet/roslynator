// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.FindSymbols;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FindSymbolCommandTests
{
    private const string UnusedMethod = "private static void Unused() { }";

    // Class with an entry point is not reported as unused.
    private static readonly string _source = $"class C {{ static void Main() {{ }} {UnusedMethod} }}";

    [Fact]
    public static async Task Project_Remove_SymbolRemoved()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _source);

        await FindUnusedSymbolsAsync(document.Project, remove: true);

        string text = await GetCurrentTextAsync(document);

        Assert.DoesNotContain(UnusedMethod, text);
        Assert.Contains("static void Main() { }", text);
    }

    [Fact]
    public static async Task Project_NoRemove_SymbolNotRemoved()
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", _source);

        await FindUnusedSymbolsAsync(document.Project, remove: false);

        Assert.Equal(_source, await GetCurrentTextAsync(document));
    }

    [Fact]
    public static async Task Project_Remove_ReferencedProjectNotChanged()
    {
        using var workspace = new AdhocWorkspace();
        Document referenced = AddProject(workspace, "A", _source);
        Document document = AddProject(workspace, "B", _source.Replace("class C", "class D"), referenced.Project.Id);

        await FindUnusedSymbolsAsync(document.Project, remove: true);

        Assert.DoesNotContain(UnusedMethod, await GetCurrentTextAsync(document));
        Assert.Equal(_source, await GetCurrentTextAsync(referenced));
    }

    [Fact]
    public static async Task Solution_Remove_SymbolsRemoved()
    {
        using var workspace = new AdhocWorkspace();
        Document first = AddProject(workspace, "A", _source);
        Document second = AddProject(workspace, "B", _source.Replace("class C", "class D"), first.Project.Id);

        await FindUnusedSymbolsAsync(workspace.CurrentSolution, remove: true);

        Assert.DoesNotContain(UnusedMethod, await GetCurrentTextAsync(first));
        Assert.DoesNotContain(UnusedMethod, await GetCurrentTextAsync(second));
    }

    [Theory]
    [InlineData("public class A { public void M() { } }")]
    [InlineData("public class A { public class B { public void M() { } } public int F; }")]
    [InlineData("public partial class A { public void M1() { } } public partial class A { public void M2() { } }")]
    [InlineData("public class A(int x) { public int M() => x; }")]
    [InlineData("public enum A { X, Y }")]
    public static async Task Project_Remove_TypeWithMembers_TypeRemoved(string source)
    {
        // Type which is not found must be preserved.
        const string other = "public interface IOther { int Value { get; } }";

        string text = await RemoveSymbolsAsync($"namespace N {{ {source} {other} }}");

        Assert.DoesNotContain("A", text);
        Assert.Contains(other, text);
    }

    [Fact]
    public static async Task Project_Remove_TypeIsOnlyContentOfFile_TypeRemoved()
    {
        string text = await RemoveSymbolsAsync("public class A { public void M() { } }");

        Assert.Equal("", text.Trim());
    }

    [Fact]
    public static async Task Project_Remove_PartialTypeInMultipleDocuments_AllPartsRemoved()
    {
        using var workspace = new AdhocWorkspace();
        Document first = AddProject(workspace, "A", "namespace N { public partial class A { public void M1() { } } }");
        Document second = workspace.AddDocument(
            first.Project.Id,
            "Test2.cs",
            SourceText.From("namespace N { public partial class A { public void M2() { } } }"));

        await FindSymbolsAsync(second.Project, new SymbolFinderOptions(), remove: true);

        Assert.DoesNotContain("class A", await GetCurrentTextAsync(first));
        Assert.DoesNotContain("class A", await GetCurrentTextAsync(second));
    }

    [Fact]
    public static async Task Project_Remove_PrimaryConstructorWithoutType_TypeNotRemoved()
    {
        string text = await RemoveSymbolsAsync(
            "namespace N { public class A(int x) { public void M() { } private int F = x; } }",
            SymbolGroupFilter.Method);

        Assert.Contains("public class A(int x)", text);
        Assert.Contains("private int F = x;", text);
        Assert.DoesNotContain("void M()", text);
    }

    [Fact]
    public static async Task Project_Remove_TopLevelStatement_NotRemoved()
    {
        const string source = "System.Console.WriteLine();";

        Assert.Equal(source, await RemoveSymbolsAsync(source));
    }

    [Fact]
    public static async Task Project_RemoveUnused_ProgramWithTopLevelStatements_OnlyUnusedMemberRemoved()
    {
        const string usedMethod = "public static void Used() { }";

        using var workspace = new AdhocWorkspace();
        Document document = AddProject(
            workspace,
            "A",
            $"Used(); public partial class Program {{ {usedMethod} {UnusedMethod} }}",
            OutputKind.ConsoleApplication);

        await FindUnusedSymbolsAsync(document.Project, remove: true);

        string text = await GetCurrentTextAsync(document);

        Assert.Contains("Used(); public partial class Program", text);
        Assert.Contains(usedMethod, text);
        Assert.DoesNotContain(UnusedMethod, text);
    }

    [Fact]
    public static async Task FindSymbols_Predicate_NamespaceAndContainingTypeDoNotHaveToMatch()
    {
        Assert.Equal(
            new[] { "M" },
            await FindSymbolNamesAsync("namespace N { class A { class B { void M() { } void M2() { } } } }", f => f.Name == "M"));
    }

    [Fact]
    public static async Task FindSymbols_Predicate_CombinedWithOtherFilters()
    {
        Assert.Equal(
            new[] { "M1" },
            await FindSymbolNamesAsync(
                "public class A { public void M1() { } private void M2() { } public int M3; public void X() { } }",
                f => f.Name.StartsWith('M'),
                VisibilityFilter.Public,
                SymbolGroupFilter.Method));
    }

    private static async Task<string[]> FindSymbolNamesAsync(
        string source,
        Func<ISymbol, bool> predicate,
        VisibilityFilter visibility = VisibilityFilter.All,
        SymbolGroupFilter symbolGroups = SymbolGroupFilter.TypeOrMember)
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", source);

        var options = new SymbolFinderOptions(
            visibility: visibility,
            symbolGroups: symbolGroups,
            rules: [new SymbolPredicateFilterRule(predicate)]);

        return (await SymbolFinder.FindSymbolsAsync(document.Project, options)).Select(f => f.Name).ToArray();
    }

    private static async Task<string> RemoveSymbolsAsync(
        string source,
        SymbolGroupFilter symbolGroups = SymbolGroupFilter.Class
            | SymbolGroupFilter.Enum
            | SymbolGroupFilter.EnumField
            | SymbolGroupFilter.Field
            | SymbolGroupFilter.Method)
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddProject(workspace, "A", source);

        await FindSymbolsAsync(
            document.Project,
            new SymbolFinderOptions(symbolGroups: symbolGroups),
            remove: true);

        return await GetCurrentTextAsync(document);
    }

    private static Document AddProject(AdhocWorkspace workspace, string name, string source, params ProjectId[] projectReferences)
    {
        return AddProject(workspace, name, source, OutputKind.DynamicallyLinkedLibrary, projectReferences);
    }

    private static Document AddProject(
        AdhocWorkspace workspace,
        string name,
        string source,
        OutputKind outputKind,
        params ProjectId[] projectReferences)
    {
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: $"{name}.csproj",
            compilationOptions: new CSharpCompilationOptions(outputKind),
            projectReferences: projectReferences.Select(f => new ProjectReference(f)),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        return workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
    }

    private static async Task<string> GetCurrentTextAsync(Document document)
    {
        SourceText text = await document.Project.Solution.Workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

        return text.ToString();
    }

    private static Task FindUnusedSymbolsAsync(ProjectOrSolution projectOrSolution, bool remove)
    {
        return FindSymbolsAsync(projectOrSolution, new SymbolFinderOptions(unused: true), remove);
    }

    private static async Task FindSymbolsAsync(ProjectOrSolution projectOrSolution, SymbolFinderOptions options, bool remove)
    {
        var command = new FindSymbolCommand(
            options,
            remove,
            dryRun: false,
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: null);

        CommandResult result = await command.ExecuteAsync(projectOrSolution);

        Assert.Equal(CommandStatus.Success, result.Status);
    }
}
