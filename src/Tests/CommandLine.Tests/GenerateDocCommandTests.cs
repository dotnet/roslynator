// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Microsoft.CodeAnalysis.VisualBasic;
using Roslynator.Documentation;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class GenerateDocCommandTests : IDisposable
{
    private readonly string _rootPath;
    private readonly string _projectPath;

    public GenerateDocCommandTests()
    {
        _rootPath = Path.Combine(Path.GetTempPath(), "RoslynatorTests_" + Guid.NewGuid().ToString("N"));
        _projectPath = Path.Combine(_rootPath, "src", "A", "A.csproj");

        Directory.CreateDirectory(Path.GetDirectoryName(_projectPath));
        File.WriteAllText(_projectPath, "");
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
            Directory.Delete(_rootPath, recursive: true);
    }

    [Theory]
    [InlineData(nameof(DocumentationHost.GitHub), "README.md")]
    [InlineData(nameof(DocumentationHost.Docusaurus), "index.md")]
    [InlineData(nameof(DocumentationHost.Sphinx), "index.md")]
    public async Task RootFile_EmptyOutputDirectory(string host, string rootFileName)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(output, Enum.Parse<DocumentationHost>(host));

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(Path.Combine(output, rootFileName)));
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", rootFileName)));
    }

    [Theory]
    [InlineData("doc/root/index.md")]
    [InlineData("root.md")]
    public async Task RootFilePath_EmptyOutputDirectory(string rootFilePath)
    {
        string output = CreateDirectory("doc");
        rootFilePath = Path.Combine(_rootPath, rootFilePath);

        CommandStatus status = await GenerateDocAsync(output, rootFilePath: rootFilePath);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(rootFilePath));
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", "README.md")));
    }

    [Fact]
    public async Task OutputDirectoryIsNotEmpty_Fail()
    {
        string output = CreateDirectory("doc");
        string filePath = Path.Combine(output, "a.txt");
        File.WriteAllText(filePath, "");

        CommandStatus status = await GenerateDocAsync(output);

        Assert.Equal(CommandStatus.Fail, status);
        Assert.Equal(filePath, Assert.Single(Directory.GetFileSystemEntries(output)));
    }

    [Fact]
    public async Task OutputDirectoryIsNotEmpty_NoDelete_Success()
    {
        string output = CreateDirectory("doc");
        string filePath = Path.Combine(output, "a.txt");
        File.WriteAllText(filePath, "");

        CommandStatus status = await GenerateDocAsync(output, noDelete: true);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(filePath));
        Assert.True(File.Exists(Path.Combine(output, "README.md")));
    }

    [Theory]
    [InlineData(null, "**/Two.cs")]
    [InlineData("**/C1.cs", null)]
    public async Task FileSystemFilter_ExcludesType(string include, string exclude)
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault(
            (include is not null) ? [include] : [],
            (exclude is not null) ? [exclude] : []);

        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(output, fileSystemFilter: filter);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(Path.Combine(output, "N", "C1", "README.md")));
        Assert.False(Directory.Exists(Path.Combine(output, "N", "Two")));
        Assert.DoesNotContain("Two", File.ReadAllText(Path.Combine(output, "README.md")));
        Assert.DoesNotContain("Two", File.ReadAllText(Path.Combine(output, "N", "README.md")));
    }

    [Theory]
    [InlineData("P.cs", "M1", "M2")]
    [InlineData("P.g2.cs", "M2", "M1")]
    public async Task FileSystemFilter_PartialType(string include, string includedMember, string excludedMember)
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([$"**/{include}"], []);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("P.cs", "namespace N; public partial class P { public void M1() { } }"),
                ("P.g2.cs", "namespace N; public partial class P { public void M2() { } }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string typePath = Path.Combine(output, "N", "P");
        string content = File.ReadAllText(Path.Combine(typePath, "README.md"));

        Assert.Contains(includedMember, content);
        Assert.DoesNotContain(excludedMember, content);
        Assert.True(File.Exists(Path.Combine(typePath, "-ctor", "README.md")));
        Assert.True(File.Exists(Path.Combine(typePath, includedMember, "README.md")));
        Assert.False(Directory.Exists(Path.Combine(typePath, excludedMember)));
    }

    [Fact]
    public async Task FileSystemFilter_PartialType_ExplicitImplementation()
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([], ["**/P.g2.cs"]);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("I.cs", "namespace N; public interface I { void M1(); void M2(); }"),
                ("P.cs", "namespace N; public partial class P : I { void I.M1() { } }"),
                ("P.g2.cs", "namespace N; public partial class P { void I.M2() { } }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string content = File.ReadAllText(Path.Combine(output, "N", "P", "README.md"));

        Assert.Contains("M1", content);
        Assert.DoesNotContain("M2", content);
        Assert.True(Directory.Exists(Path.Combine(output, "N", "P", "N-I-M1")));
        Assert.False(Directory.Exists(Path.Combine(output, "N", "P", "N-I-M2")));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task ExcludedType_IsNotListed(bool useFileSystemFilter, bool includeAllDerivedTypes)
    {
        string output = Path.Combine(_rootPath, "doc");
        FileSystemFilter filter = null;

        if (useFileSystemFilter)
        {
            filter = FileSystemFilter.CreateOrDefault([], ["**/Excluded*.cs"]);
            filter.RootDirectoryPath = _rootPath;
        }

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            ignoredNames: (useFileSystemFilter) ? [] : ["N.Excluded1", "N.S2.S4.Excluded2"],
            includeAllDerivedTypes: includeAllDerivedTypes,
            files:
            [
                ("B.cs", "namespace N; public class B { }"),
                ("D.cs", "namespace N; public class D : B { }"),
                ("Excluded1.cs", "namespace N; public class Excluded1 : B { }"),
                ("C.cs", "namespace N.S2.S3; public class C { }"),
                ("Excluded2.cs", "namespace N.S2.S4; public class Excluded2 { }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string typeContent = File.ReadAllText(Path.Combine(output, "N", "B", "README.md"));

        Assert.Contains("../D/README.md", typeContent);
        Assert.DoesNotContain("Excluded1", typeContent);
        Assert.DoesNotContain("Excluded1", File.ReadAllText(Path.Combine(output, "N", "README.md")));

        string namespaceContent = File.ReadAllText(Path.Combine(output, "N", "S2", "README.md"));

        Assert.Contains("S3/README.md", namespaceContent);
        Assert.DoesNotContain("S4", namespaceContent);
    }

    [Fact]
    public async Task FileSystemFilter_PartialType_AllFilesExcluded()
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([], ["**/P*.cs"]);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("C.cs", "namespace N; public class C { }"),
                ("P.cs", "namespace N; public partial class P { }"),
                ("P.g2.cs", "namespace N; public partial class P { }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(Directory.Exists(Path.Combine(output, "N", "C")));
        Assert.False(Directory.Exists(Path.Combine(output, "N", "P")));
    }

    [Fact]
    public async Task ExtensionBlock_MembersOfClass()
    {
        string output = await GenerateExtensionBlockDocAsync();

        string page = ReadPage(output, "N", "E");

        Assert.Contains("| Property | Summary |", page);
        Assert.Contains("| [extension(Foo).Len](Len/README.md#", page);
        Assert.Contains("| [extension(String).Len](Len/README.md#", page);
        Assert.Contains(") | Gets length\\. |", page);
        Assert.Contains("| [extension(String).Rep(Int32)](Rep/README.md) | \\[deprecated\\] Repeats\\. |", page);
        Assert.Contains("| [extension(Foo).Addition(Foo, Foo)](op_Addition/README.md) | |", page);
        Assert.Contains("| [extension\\<T\\>(T\\[\\]).First()](First/README.md) | |", page);
        Assert.Contains("| [Old(String)](Old/README.md) | Old way\\. |", page);
        Assert.DoesNotContain("Hidden", page);
        Assert.DoesNotContain("Inherited from", page);
    }

    [Fact]
    public async Task ExtensionBlock_Member()
    {
        string output = await GenerateExtensionBlockDocAsync();

        string page = ReadPage(output, "N", "E", "Rep");

        Assert.Contains("# E\\.extension\\(String\\)\\.Rep\\(Int32\\) Method", page);
        Assert.Contains("**Containing Type**: [E](../README.md)", page);

        const string expectedDefinition = """
```csharp
extension(string s)
{
    [Obsolete]
    public string Rep(int n)
}
```
""";

        Assert.Contains(expectedDefinition.Replace("\r\n", "\n"), page);

        Assert.Contains("**s** &ensp; [String](https://docs.microsoft.com/en-us/dotnet/api/system.string)\n\nThe text\\.", page);
        Assert.Contains("**n** &ensp; [Int32]", page);
    }

    [Fact]
    public async Task ExtensionBlock_MembersWithSameNameInDifferentBlocks()
    {
        string output = await GenerateExtensionBlockDocAsync();

        string page = ReadPage(output, "N", "E", "Len");

        Assert.Contains("# E\\.Len Property", page);
        Assert.Contains("## Overloads", page);
        Assert.Contains("## extension\\(Foo\\)\\.Len", page);
        Assert.Contains("## extension\\(String\\)\\.Len", page);
    }

    [Fact]
    public async Task ExtensionBlock_MembersOfDifferentKindWithSameName()
    {
        const string source = """
namespace N;

public class Foo { }

public static class E
{
    public static int Count(this Foo f) => 0;

    public static int Max => 0;

    public static int Single(this Foo f) => 0;

    extension(string s)
    {
        public int Count => 0;
        public int Max() => 0;
    }
}
""";
        string output = CreateDirectory("doc");

        Assert.Equal(CommandStatus.Success, await GenerateDocAsync(output, files: [("E.cs", source)]));

        string classPage = ReadPage(output, "N", "E");

        AssertPage("Count", "Count(Foo)", "extension(String).Count");
        AssertPage("Max", "Max", "extension(String).Max()");

        Assert.Contains("| [Single(Foo)](Single/README.md) |", classPage);
        Assert.Contains("# E\\.Single\\(Foo\\) Method", ReadPage(output, "N", "E", "Single"));

        void AssertPage(string name, params string[] members)
        {
            string page = ReadPage(output, "N", "E", name);

            Assert.StartsWith($"# E\\.{name} Member\n", page);
            Assert.Contains("| Member | Summary |", page);

            foreach (string member in members)
            {
                Match match = Regex.Match(classPage, $@"\[{Regex.Escape(member)}\]\({name}/README\.md#(?<id>\d+)\)");

                Assert.True(match.Success, member);
                Assert.Contains($"<a id=\"{match.Groups["id"].Value}\"></a>", page);
                Assert.Contains($"[{member}](#{match.Groups["id"].Value})", page);
            }
        }
    }

    [Fact]
    public async Task ExtensionBlock_ExtendedExternalType()
    {
        string output = await GenerateExtensionBlockDocAsync();

        string page = ReadPage(output, "System", "String");

        Assert.Contains("| Extension Property | Summary |", page);
        Assert.Contains("| [extension(String).Len](../../N/E/Len/README.md#", page);
        Assert.Contains("| Extension Method | Summary |", page);
        Assert.Contains("| [extension(String).Rep(Int32)](../../N/E/Rep/README.md) |", page);
        Assert.Contains("| [Old(String)](../../N/E/Old/README.md) |", page);
        Assert.DoesNotContain("Extension Operator", page);

        // type is extended only by a member of an extension block
        Assert.Contains("| [extension(Int64).L](../../N/OnlyBlock/L/README.md) |", ReadPage(output, "System", "Int64"));
        Assert.Contains("[Int64]", ReadPage(output));
    }

    [Fact]
    public async Task ExtensionBlock_ExtendedType()
    {
        string output = await GenerateExtensionBlockDocAsync();

        string page = ReadPage(output, "N", "Foo");

        Assert.Contains("[Extension Properties](#extension-properties)", page);
        Assert.Contains("[Extension Operators](#extension-operators)", page);
        Assert.DoesNotContain("Extension Methods", page);
        Assert.Contains("## Extension Properties", page);
        Assert.Contains("| [extension(Foo).Len](../E/Len/README.md#", page);
        Assert.Contains("## Extension Operators", page);
        Assert.Contains("| [extension(Foo).Addition(Foo, Foo)](../E/op_Addition/README.md) |", page);
    }

    [Fact]
    public async Task ExtensionBlock_FlatNamespaces()
    {
        string output = await GenerateExtensionBlockDocAsync(FilesLayout.FlatNamespaces);

        string page = ReadPage(output, "N.E");

        Assert.Contains("| [extension(String).Rep(Int32)](../N.E.Rep/README.md) |", page);
        Assert.Contains("| [extension(Foo).Addition(Foo, Foo)](../N.E.op_Addition/README.md) |", page);
        Assert.True(File.Exists(Path.Combine(output, "N.E.op_Addition", "README.md")));
    }

    [Fact]
    public async Task ExtensionBlock_ExcludedFile()
    {
        string output = Path.Combine(_rootPath, "doc");

        FileSystemFilter filter = FileSystemFilter.CreateOrDefault([], ["**/E2.cs"]);
        filter.RootDirectoryPath = _rootPath;

        CommandStatus status = await GenerateDocAsync(
            output,
            fileSystemFilter: filter,
            files:
            [
                ("E1.cs", "namespace N; public static partial class E { extension(string s) { public int P1 => 0; } }"),
                ("E2.cs", "namespace N; public static partial class E { extension(string s) { public int P2 => 0; } }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string page = ReadPage(output, "N", "E");

        Assert.Contains("extension(String).P1", page);
        Assert.DoesNotContain("P2", page);
    }

    [Fact]
    public async Task ExtensionBlock_InvalidBlockIsOmitted()
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            files: [("E.cs", "namespace N; public static class E { extension(__arglist) { public int P => 0; } }")]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.DoesNotContain("extension", ReadPage(output, "N", "E"));
    }

    private async Task<string> GenerateExtensionBlockDocAsync(FilesLayout filesLayout = FilesLayout.Hierarchical)
    {
        const string source = """
using System;

namespace N;

public class Foo { }

public static class E
{
    /// <summary>Old way.</summary>
    public static int Old(this string s) => 0;

    /// <param name="s">The text.</param>
    extension(string s)
    {
        /// <summary>Gets length.</summary>
        public int Len => 0;

        /// <summary>Repeats.</summary>
        [Obsolete]
        public string Rep(int n) => s;

        internal int Hidden => 0;
    }

    extension(Foo)
    {
        public static int Len => 0;
        public static Foo operator +(Foo a, Foo b) => a;
    }

    extension<T>(T[] items)
    {
        public T First() => items[0];
    }
}

public static class OnlyBlock
{
    extension(long l)
    {
        public int L => 0;
    }
}
""";
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(output, filesLayout: filesLayout, files: [("E.cs", source)]);

        Assert.Equal(CommandStatus.Success, status);

        return output;
    }

    private static string ReadPage(string output, params string[] segments)
    {
        return File.ReadAllText(Path.Combine([output, .. segments, "README.md"])).Replace("\r\n", "\n");
    }

    [Theory]
    [InlineData(nameof(DocumentationHost.GitHub), nameof(FilesLayout.Hierarchical), "README.md", "Global/C")]
    [InlineData(nameof(DocumentationHost.GitHub), nameof(FilesLayout.FlatNamespaces), "README.md", "C")]
    [InlineData(nameof(DocumentationHost.Docusaurus), nameof(FilesLayout.Hierarchical), "index.md", "Global/C")]
    [InlineData(nameof(DocumentationHost.Docusaurus), nameof(FilesLayout.FlatNamespaces), "index.md", "C")]
    [InlineData(nameof(DocumentationHost.Sphinx), nameof(FilesLayout.Hierarchical), "index.md", "Global/C")]
    [InlineData(nameof(DocumentationHost.Sphinx), nameof(FilesLayout.FlatNamespaces), "index.md", "C")]
    public async Task GlobalNamespace(string host, string filesLayout, string fileName, string typePath)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            Enum.Parse<DocumentationHost>(host),
            filesLayout: Enum.Parse<FilesLayout>(filesLayout),
            files:
            [
                ("C.cs", "public class C { public int F; }"),
                ("D.cs", "namespace N; public class D { }"),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string namespacePath = Path.Combine(output, "Global", fileName);
        string content = File.ReadAllText(namespacePath);

        Assert.Contains($"[C]({((typePath == "C") ? "../C" : "C")}/{fileName})", content);
        Assert.DoesNotContain("[D]", content);

        if (host == nameof(DocumentationHost.Docusaurus))
            Assert.Contains("sidebar_label: <global namespace>", content);

        AssertLink(Path.Combine(output, fileName), $"Global/{fileName}", namespacePath);

        AssertLink(
            Path.Combine(output, typePath, fileName),
            (typePath == "C") ? $"../Global/{fileName}" : $"../{fileName}",
            namespacePath);
    }

    [Fact]
    public async Task GlobalNamespace_IgnoredTitleParts()
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            ignoredTitleParts: SymbolTitleParts.ContainingNamespace,
            files: [("C.cs", "public class C { }")]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.Contains(@"# \<global namespace\>", File.ReadAllText(Path.Combine(output, "Global", "README.md")));
    }

    [Fact]
    public async Task GlobalNamespace_NoTypes()
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(output);

        Assert.Equal(CommandStatus.Success, status);
        Assert.False(Directory.Exists(Path.Combine(output, "Global")));
    }

    private static void AssertLink(string filePath, string url, string expectedPath)
    {
        Assert.Contains($"]({url})", File.ReadAllText(filePath));
        Assert.Equal(Path.GetFullPath(expectedPath), Path.GetFullPath(Path.Combine(Path.GetDirectoryName(filePath), url)));
    }

    [Fact]
    public async Task FlatNamespaces_Operators()
    {
        string output = await GenerateFlatNamespacesDocAsync("""
namespace N;

public class C
{
    public static C operator +(C a, C b) => a;
    public static implicit operator int(C a) => 0;
    public static explicit operator string(C a) => "";
}
""");

        AssertDirectories(output, "N", "N.C", "N.C.C", "N.C.op_Addition", "N.C.op_Explicit", "N.C.op_Implicit");

        string content = File.ReadAllText(Path.Combine(output, "N.C", "README.md"));

        Assert.Contains("(../N.C.op_Addition/README.md)", content);
        Assert.Contains("(../N.C.op_Explicit/README.md", content);
        Assert.Contains("(../N.C.op_Implicit/README.md", content);
    }

    [Fact]
    public async Task FlatNamespaces_GenericTypes()
    {
        string output = await GenerateFlatNamespacesDocAsync("""
namespace N;

public class C { public void M() { } }

public class C<T> { public void M() { } public class D { } }

public class C<T, U> { public void M() { } }
""");

        AssertDirectories(
            output,
            "N",
            "N.C",
            "N.C.C",
            "N.C.M",
            "N.C-1",
            "N.C-1.C",
            "N.C-1.D",
            "N.C-1.D.D",
            "N.C-1.M",
            "N.C-2",
            "N.C-2.C",
            "N.C-2.M");

        string content = File.ReadAllText(Path.Combine(output, "N", "README.md"));

        Assert.Contains("(../N.C/README.md)", content);
        Assert.Contains("(../N.C-1/README.md)", content);
        Assert.Contains("(../N.C-2/README.md)", content);
    }

    [Fact]
    public async Task FlatNamespaces_ExplicitImplementations()
    {
        string output = await GenerateFlatNamespacesDocAsync("""
namespace N;

public interface I<T> { void M(); int this[int i] { get; } }

public class C : I<int>, I<string>
{
    public void M() { }
    public int this[int i] => 0;
    void I<int>.M() { }
    int I<int>.this[int i] => 0;
    void I<string>.M() { }
    int I<string>.this[int i] => 0;
}
""");

        AssertDirectories(
            output,
            "N",
            "N.C",
            "N.C.C",
            "N.C.M",
            "N.C.this",
            "N.C.N-I-System-Int32--Item",
            "N.C.N-I-System-Int32--M",
            "N.C.N-I-System-String--Item",
            "N.C.N-I-System-String--M",
            "N.I-1",
            "N.I-1.M",
            "N.I-1.this");
    }

    [Theory]
    [InlineData(nameof(FilesLayout.Hierarchical), "N/C/")]
    [InlineData(nameof(FilesLayout.FlatNamespaces), "N.C.")]
    public async Task ExplicitlyImplementedOperators(string filesLayout, string prefix)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            filesLayout: Enum.Parse<FilesLayout>(filesLayout),
            files:
            [
                ("C.cs", """
namespace N;

public interface I<T> where T : I<T>
{
    static abstract T operator +(T a, T b);
    static abstract bool operator <(T a, T b);
    static abstract bool operator >(T a, T b);
    static abstract implicit operator int(T a);
}

public class C : I<C>
{
    static C I<C>.operator +(C a, C b) => a;
    static bool I<C>.operator <(C a, C b) => true;
    static bool I<C>.operator >(C a, C b) => true;
    static implicit I<C>.operator int(C a) => 0;
}
"""),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        foreach (string name in new[] { "op_Addition", "op_LessThan", "op_GreaterThan", "op_Implicit" })
            Assert.True(File.Exists(Path.Combine(output, prefix + "N-I-N-C--" + name, "README.md")), name);
    }

    [Theory]
    [InlineData(nameof(FilesLayout.Hierarchical), "N/C", "N-I-M/README.md")]
    [InlineData(nameof(FilesLayout.FlatNamespaces), "N.C", "../N.C.N-I-M/README.md")]
    public async Task ExplicitImplementations_GenericOverload(string filesLayout, string typePath, string url)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            filesLayout: Enum.Parse<FilesLayout>(filesLayout),
            files:
            [
                ("C.cs", """
namespace N;

public interface I { void M(int a); void M<T>(T a); }

public class C : I { void I.M(int a) { } void I.M<T>(T a) { } }
"""),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string content = File.ReadAllText(Path.Combine(output, typePath, "README.md"));

        Assert.True(File.Exists(Path.Combine(output, typePath, url)));
        Assert.Equal(2, content.Split($"]({url}").Length - 1);
        Assert.DoesNotContain("N-I-M-", content);
    }

    [Theory]
    [InlineData(nameof(FilesLayout.Hierarchical), "N/C", "Dispose/README.md")]
    [InlineData(nameof(FilesLayout.FlatNamespaces), "N.C", "../N.C.Dispose/README.md")]
    public async Task VisualBasic_ImplementedMember(string filesLayout, string typePath, string url)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            filesLayout: Enum.Parse<FilesLayout>(filesLayout),
            language: LanguageNames.VisualBasic,
            files:
            [
                ("C.vb", """
Namespace N
    Public Class C
        Implements System.IDisposable

        Public Sub Dispose() Implements System.IDisposable.Dispose
        End Sub

        Protected Overridable Sub Dispose(disposing As Boolean)
        End Sub
    End Class
End Namespace
"""),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string content = File.ReadAllText(Path.Combine(output, typePath, "README.md"));

        Assert.True(File.Exists(Path.Combine(output, typePath, url)));
        Assert.Equal(2, content.Split($"]({url}").Length - 1);
    }

    [Fact]
    public async Task VisualBasic_Module()
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            language: LanguageNames.VisualBasic,
            files:
            [
                ("M.vb", """
Namespace N
    Public Class C
    End Class

    Public Module M
        <System.Runtime.CompilerServices.Extension>
        Public Sub A(c As C)
        End Sub
    End Module
End Namespace
"""),
            ]);

        Assert.Equal(CommandStatus.Success, status);
        Assert.True(File.Exists(Path.Combine(output, "N", "M", "README.md")));
        Assert.Contains("[M](M/README.md)", File.ReadAllText(Path.Combine(output, "N", "README.md")));
        Assert.Contains("../M/A/README.md", File.ReadAllText(Path.Combine(output, "N", "C", "README.md")));
    }

    [Fact]
    public async Task Sphinx_OverloadLinkTargetIsOnSeparateLine()
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            DocumentationHost.Sphinx,
            files:
            [
                ("A.cs", """
namespace N;

public class Foo { }

public static class A
{
    public static void Go(this Foo f) { }
    public static void Go(this string s) { }
}
"""),
            ]);

        Assert.Equal(CommandStatus.Success, status);

        string[] lines = File.ReadAllLines(Path.Combine(output, "N", "A", "Go", "index.md"));

        Assert.Equal(2, lines.Count(f => f.EndsWith(")=")));
        Assert.All(lines.Where(f => f.EndsWith(")=")), f => Assert.Matches(@"^\(\d+\)=$", f));
    }

    private async Task<string> GenerateFlatNamespacesDocAsync(string source)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            filesLayout: FilesLayout.FlatNamespaces,
            files: [("C.cs", source)]);

        Assert.Equal(CommandStatus.Success, status);

        return output;
    }

    [Theory]
    [InlineData(false, "public class C1 : Exception")]
    [InlineData(true, "public class C1 : System.Exception")]
    public async Task IncludeSystemNamespace(bool includeSystemNamespace, string expected)
    {
        string output = CreateDirectory("doc");

        CommandStatus status = await GenerateDocAsync(
            output,
            includeSystemNamespace: includeSystemNamespace,
            files: [("C1.cs", "namespace N; public class C1 : System.Exception { }")]);

        Assert.Equal(CommandStatus.Success, status);

        Assert.Contains(expected, File.ReadAllText(Path.Combine(output, "N", "C1", "README.md")));
    }

    private static void AssertDirectories(string output, params string[] expected)
    {
        Assert.Equal(
            expected.OrderBy(f => f, StringComparer.Ordinal),
            Directory.GetDirectories(output).Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.Ordinal));
    }

    private string CreateDirectory(string name)
    {
        return Directory.CreateDirectory(Path.Combine(_rootPath, name)).FullName;
    }

    private async Task<CommandStatus> GenerateDocAsync(
        string output,
        DocumentationHost host = DocumentationHost.GitHub,
        string rootFilePath = null,
        bool noDelete = false,
        FileSystemFilter fileSystemFilter = null,
        string[] ignoredNames = null,
        bool includeAllDerivedTypes = false,
        bool includeSystemNamespace = false,
        FilesLayout filesLayout = FilesLayout.Hierarchical,
        SymbolTitleParts ignoredTitleParts = SymbolTitleParts.None,
        string language = LanguageNames.CSharp,
        (string name, string source)[] files = null)
    {
        using var workspace = new AdhocWorkspace();

        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            language,
            filePath: _projectPath,
            compilationOptions: (language == LanguageNames.CSharp)
                ? new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                : new VisualBasicCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));

        files ??= new (string name, string source)[]
        {
            ("C1.cs", "namespace N; public class C1 { public void M() { } }"),
            ("Two.cs", "namespace N; public class Two { public void M() { } }"),
        };

        foreach ((string name, string source) in files)
        {
            project = workspace.AddDocument(DocumentInfo.Create(
                DocumentId.CreateNewId(project.Id),
                name,
                loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
                filePath: Path.Combine(Path.GetDirectoryName(_projectPath), name))).Project;
        }

        var options = new GenerateDocCommandLineOptions()
        {
            Heading = "API",
            Output = output,
            RootFilePath = rootFilePath,
            NoDelete = noDelete,
            IgnoredNames = ignoredNames,
            IncludeAllDerivedTypes = includeAllDerivedTypes,
            IncludeSystemNamespace = includeSystemNamespace,
            MaxDerivedTypes = 5,
        };

        var command = new GenerateDocCommand(
            options,
            depth: DocumentationDepth.Member,
            ignoredRootParts: RootDocumentationParts.None,
            ignoredNamespaceParts: NamespaceDocumentationParts.None,
            ignoredTypeParts: TypeDocumentationParts.None,
            ignoredMemberParts: MemberDocumentationParts.None,
            ignoredCommonParts: CommonDocumentationParts.None,
            ignoredTitleParts: ignoredTitleParts,
            omitMemberParts: OmitMemberParts.None,
            includeContainingNamespaceFilter: IncludeContainingNamespaceFilter.None,
            visibility: Visibility.Public,
            documentationHost: host,
            filesLayout: filesLayout,
            groupByCommonNamespace: false,
            inheritanceStyle: InheritanceStyle.Horizontal,
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: fileSystemFilter);

        CommandResult result = await command.ExecuteAsync(project);

        return result.Status;
    }
}
