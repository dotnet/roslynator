// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Newtonsoft.Json;
using Roslynator.Documentation;
using Roslynator.Documentation.Json;
using Roslynator.FindSymbols;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class ListSymbolsExtensionBlockTests
{
    private const string Source = """
using System.Collections.Generic;

namespace N
{
    public class Foo
    {
        private Foo() { }
    }

    public static class E
    {
        public static int Old(this string s) => 0;

        extension(string s)
        {
            public int Len => s.Length;
            public string Rep(int n) => s;
            internal int Hidden => 0;
        }

        extension(Foo)
        {
            public static int Count => 0;
        }

        extension(Foo f)
        {
            public int Len => 0;
        }

        extension<T>(IEnumerable<T> source) where T : class
        {
            public bool IsEmpty => true;
            public static IEnumerable<T> operator +(IEnumerable<T> a, IEnumerable<T> b) => a;
        }

        extension(long l)
        {
            internal int OnlyHidden => 0;
        }
    }
}
""";

    private const string Expected = """
namespace N

  public static class E

    public static int Old(this string s);

    extension(N.Foo)

      public static int Count { get; }

    extension(N.Foo f)

      public int Len { get; }

    extension(string s)

      public int Len { get; }

      public string Rep(int n);

    extension<T>(System.Collections.Generic.IEnumerable<T> source) where T : class

      public bool IsEmpty { get; }

      public static System.Collections.Generic.IEnumerable<T> operator +(System.Collections.Generic.IEnumerable<T> a, System.Collections.Generic.IEnumerable<T> b);

  public class Foo
""";

    [Fact]
    public static void Source_MembersAreInBlock()
    {
        Assert.Equal(Normalize(Expected), ListSymbols(CreateCompilation(Source).Assembly));
    }

    [Fact]
    public static void Metadata_OutputIsSameAsForSource()
    {
        Assert.Equal(Normalize(Expected), ListSymbols(EmitAndLoad(CreateCompilation(Source))));
    }

    [Fact]
    public static void TypeHierarchy_MembersAreInBlock()
    {
        string text = ListSymbols(
            CreateCompilation("namespace N; public static class E { extension(string s) { public int Len => 0; } }").Assembly,
            SymbolDefinitionListLayout.TypeHierarchy);

        Assert.EndsWith(
            Normalize("""
  public static class N.E

    extension(string s)

      public int Len { get; }
"""),
            text);
    }

    [Fact]
    public static void BlocksWithSameDeclaration_AreMerged()
    {
        const string source = """
public static class E
{
    extension(string s) { public int B => 0; }
    extension(string s) { public int A => 0; }
}
""";

        const string expected = """
public static class E

  extension(string s)

    public int A { get; }
    public int B { get; }
""";

        Compilation compilation = CreateCompilation(source);

        Assert.Equal(Normalize(expected), ListSymbols(compilation.Assembly));
        Assert.Equal(Normalize(expected), ListSymbols(EmitAndLoad(compilation)));
    }

    [Fact]
    public static void ExplicitImplementations_AreSortedByNamespaceOfInterface()
    {
        const string source = """
namespace A { public interface IZ { void M(); } }
namespace B { public interface IA { void M(); } }
namespace N { public class C : A.IZ, B.IA { void B.IA.M() { } void A.IZ.M() { } } }
""";
        using var stringWriter = new StringWriter();
        using var writer = new SymbolDefinitionTextWriter(
            stringWriter,
            new SymbolFilterOptions(visibility: VisibilityFilter.All),
            CreateFormat());

        writer.WriteDocument([CreateCompilation(source).Assembly]);

        string text = stringWriter.ToString();

        int index1 = text.IndexOf("void A.IZ.M();", StringComparison.Ordinal);
        int index2 = text.IndexOf("void B.IA.M();", StringComparison.Ordinal);

        Assert.True(index1 >= 0 && index1 < index2, text);
    }

    [Theory]
    [InlineData("extension(ref int i)")]
    [InlineData("extension((int a, System.Func<(int, int), string> b) t)")]
    public static void Declaration(string declaration)
    {
        string text = ListSymbols(CreateCompilation($"public static class E {{ {declaration} {{ public int P => 0; }} }}").Assembly);

        Assert.Contains("  " + declaration + "\n\n    public int P { get; }", text);
    }

    [Fact]
    public static void ParameterAttributes()
    {
        const string source = """
public class XAttribute : System.Attribute { }

public static class E
{
    extension([X] string s) { public void M([X] int p) { } }
}
""";
        string text = ListSymbols(CreateCompilation(source).Assembly);

        Assert.Contains("extension([XAttribute] string s)", text);
        Assert.Contains("public void M([XAttribute] int p);", text);
    }

    [Theory]
    [InlineData("(int, int) M([X] int a, [X] (int, int) b)", "(int, int) M([XAttribute] int a, [XAttribute] (int, int) b);")]
    [InlineData("(int, int)[] M<T>([X] T a) where T : new()", "(int, int)[] M<T>([XAttribute] T a) where T : new();")]
    public static void ParameterAttributes_ReturnTypeIsTuple(string declaration, string expected)
    {
        string source = $$"""
public class XAttribute : System.Attribute { }

public static class E
{
    extension(string s) { public {{declaration}} => default; }
}

public class C
{
    public {{declaration}} => default;
}
""";
        string text = ListSymbols(CreateCompilation(source).Assembly);

        Assert.Contains("\n    public " + expected, text);
        Assert.Contains("\n  public " + expected, text);
    }

    [Fact]
    public static void ParameterAttributes_ReturnTypeIsArray()
    {
        const string source = """
public class XAttribute : System.Attribute { }

public class C
{
    public int[] this[[X] int i] => null;
}
""";
        Assert.Contains("public int[] this[[XAttribute] int i] { get; }", ListSymbols(CreateCompilation(source).Assembly));
    }

    [Fact]
    public static void WrapParameters_ReturnTypeIsTuple()
    {
        const string source = "public class C { public (int, int) M(int a, (int, int) b) => default; }";

        using var stringWriter = new StringWriter();
        using var writer = new SymbolDefinitionTextWriter(
            stringWriter,
            CreateFilter(),
            new DefinitionListFormat(wrapListOptions: WrapListOptions.Parameters));

        writer.WriteDocument([CreateCompilation(source).Assembly]);

        Assert.Contains("public (int, int) M(\n    int a,\n    (int, int) b);", Normalize(stringWriter.ToString()));
    }

    [Fact]
    public static void Metadata_ReturnTypeIsTupleAndParameterIsNullable()
    {
        const string source = """
#nullable enable
public static class E
{
    extension(string s) { public (int Index, int Length) Find(string? value) => default; }
}
""";
        string text = ListSymbols(EmitAndLoad(CreateCompilation(source)));

        Assert.Contains("public (int Index, int Length) Find([", text);
    }

    [Fact]
    public static void InvalidBlock_IsOmitted()
    {
        const string source = "public static class E { extension(__arglist) { public int P => 0; } }";

        Compilation compilation = CreateCompilation(source, allowErrors: true);

        Assert.Equal("public static class E", ListSymbols(compilation.Assembly));
    }

    [Fact]
    public static void Json_MembersAreInBlock()
    {
        Compilation compilation = CreateCompilation("public static class E { extension(string s) { public int Len => 0; } }");

        using var stringWriter = new StringWriter();
        using (var jsonWriter = new JsonTextWriter(stringWriter))
        using (var writer = new SymbolDefinitionJsonWriter(jsonWriter, CreateFilter(), CreateFormat()))
        {
            writer.WriteDocument([compilation.Assembly]);
        }

        Assert.Contains(
            """{"type":"public static class E","types":[{"type":"extension(string s)","members":["public int Len { get; }"]}]}""",
            stringWriter.ToString());
    }

    private static string ListSymbols(IAssemblySymbol assembly, SymbolDefinitionListLayout layout = SymbolDefinitionListLayout.NamespaceList)
    {
        using var stringWriter = new StringWriter();
        using var writer = new SymbolDefinitionTextWriter(stringWriter, CreateFilter(), CreateFormat(layout));

        writer.WriteDocument([assembly]);

        string text = Normalize(stringWriter.ToString());

        // remove list of assemblies
        return text.Substring(text.IndexOf("\n\n", StringComparison.Ordinal)).TrimStart('\n');
    }

    private static SymbolFilterOptions CreateFilter()
    {
        return new(visibility: VisibilityFilter.Public);
    }

    private static DefinitionListFormat CreateFormat(SymbolDefinitionListLayout layout = SymbolDefinitionListLayout.NamespaceList)
    {
        return new(layout: layout, parts: SymbolDefinitionPartFilter.All & ~SymbolDefinitionPartFilter.AssemblyAttributes);
    }

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n").Trim('\n');
    }

    private static CSharpCompilation CreateCompilation(string source, bool allowErrors = false)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp14))],
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        if (!allowErrors)
            Assert.Empty(compilation.GetDiagnostics().Where(f => f.Severity == DiagnosticSeverity.Error));

        return compilation;
    }

    private static IAssemblySymbol EmitAndLoad(Compilation compilation)
    {
        using var stream = new MemoryStream();

        Assert.True(compilation.Emit(stream).Success);

        MetadataReference reference = MetadataReference.CreateFromImage(ImmutableArray.Create(stream.ToArray()));

        CSharpCompilation newCompilation = CSharpCompilation.Create("Test2", references: GetReferences().Append(reference));

        return (IAssemblySymbol)newCompilation.GetAssemblyOrModuleSymbol(reference);
    }

    private static IEnumerable<MetadataReference> GetReferences()
    {
        return ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))
            .Split(Path.PathSeparator)
            .Where(f => Path.GetFileName(f).StartsWith("System.", StringComparison.Ordinal))
            .Select(f => MetadataReference.CreateFromFile(f));
    }
}
