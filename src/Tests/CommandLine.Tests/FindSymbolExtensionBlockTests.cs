// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Roslynator.FindSymbols;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FindSymbolExtensionBlockTests
{
    private const string Source = """
static class E
{
    extension(string s)
    {
        public int P1 => s.Length;
        public int P2 => s.Length;
        public void M1() { }
        public void M2() { }
    }
}

class C
{
    void M(string s)
    {
        _ = s.P1;
        s.M1();
    }
}
""";

    [Fact]
    public static async Task FindSymbols_ExtensionBlock_MembersAreFound()
    {
        ImmutableArray<ISymbol> symbols = await FindSymbolsAsync(new SymbolFinderOptions());

        Assert.Equal(
            new[] { "C", "E", "M", "M1", "M2", "P1", "P2" },
            symbols.Select(f => f.Name).OrderBy(f => f, StringComparer.Ordinal));
    }

    [Fact]
    public static async Task FindSymbols_Unused_ClassWithExtensionBlockIsNotReported()
    {
        ImmutableArray<ISymbol> symbols = await FindSymbolsAsync(new SymbolFinderOptions(unused: true));

        Assert.Equal(
            new[] { "C", "M2", "P2" },
            symbols.Select(f => f.Name).OrderBy(f => f, StringComparer.Ordinal));
    }

    [Fact]
    public static async Task SymbolFilterOptions_ExtensionBlock_IsNotMatch()
    {
        using var workspace = new AdhocWorkspace();

        Compilation compilation = await CreateProject(workspace).GetCompilationAsync();

        INamedTypeSymbol extensionBlock = compilation.GetTypeByMetadataName("E").GetTypeMembers().Single();

        Assert.Equal(TypeKind.Extension, extensionBlock.TypeKind);
        Assert.False(SymbolFilterOptions.Default.IsMatch(extensionBlock));
    }

    private static async Task<ImmutableArray<ISymbol>> FindSymbolsAsync(SymbolFinderOptions options)
    {
        using var workspace = new AdhocWorkspace();

        return await SymbolFinder.FindSymbolsAsync(CreateProject(workspace), options);
    }

    private static Project CreateProject(AdhocWorkspace workspace)
    {
        var trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");

        return workspace.CurrentSolution
            .AddProject("Test", "Test", LanguageNames.CSharp)
            .WithParseOptions(new CSharpParseOptions(LanguageVersion.CSharp14))
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(trustedAssemblies
                .Split(Path.PathSeparator)
                .Where(f => Path.GetFileName(f).StartsWith("System.", StringComparison.Ordinal))
                .Select(f => MetadataReference.CreateFromFile(f)))
            .AddDocument("Test.cs", Source)
            .Project;
    }
}
