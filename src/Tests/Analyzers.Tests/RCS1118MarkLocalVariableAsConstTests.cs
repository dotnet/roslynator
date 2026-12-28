// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.Analysis.MarkLocalVariableAsConst;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1118MarkLocalVariableAsConstTests : AbstractCSharpDiagnosticVerifier<LocalDeclarationStatementAnalyzer, MarkLocalVariableAsConstCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.MarkLocalVariableAsConst;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task Test_ConstantValue()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        [|string|] s = "a";
        string s2 = s + "b";
    }
}
""", """
class C
{
    void M()
    {
        const string s = "a";
        string s2 = s + "b";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task Test_NullableReferenceType()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M()
    {
        [|var|] s = "a";
        string s2 = s + "b";
    }
}
""", """
#nullable enable

class C
{
    void M()
    {
        const string s = "a";
        string s2 = s + "b";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_InterpolatedString()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        string s = $"a";
        string s2 = $"a" + "";
        string s3 = $"a";
    }
}
""", options: WellKnownCSharpTestOptions.Default_CSharp9);
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_RefParameter()
    {
        await VerifyNoDiagnosticAsync(@"
public static class C
{
    static int Foo(int p)
    {
        int x = default;
        Bar(ref x, p);

        return x;
    }

    public static int Bar(this ref int p1, int p2)
    {
        return p1 + p2;
    }
}");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_RefParameter_ExtensionMethod()
    {
        await VerifyNoDiagnosticAsync(@"
public static class C
{
    static int Foo(int p)
    {
        int x = default;
        x.Bar(p);

        return x;
    }

    public static int Bar(this ref int p1, int p2)
    {
        return p1 + p2;
    }
}");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_InArgument()
    {
        await VerifyNoDiagnosticAsync(@"
public static class C
{
    static void Foo()
    {
        int x = 0;
        Bar(in x);
    }

    public static void Bar(in int p)
    {
    }
}");
    }

#if ROSLYN_TEST_4_8_OR_GREATER
    // Test source uses a 'ref readonly' parameter (C# 12 / Roslyn 4.8).
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_InArgument_RefReadOnlyParameter()
    {
        await VerifyNoDiagnosticAsync(@"
public static class C
{
    static void Foo()
    {
        int x = 0;
        Bar(in x);
    }

    public static void Bar(ref readonly int p)
    {
    }
}");
    }

#endif

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task Test_InParameter_WithoutInKeyword()
    {
        await VerifyDiagnosticAndFixAsync(@"
public static class C
{
    static void Foo()
    {
        [|int|] x = 0;
        Bar(x);
    }

    public static void Bar(in int p)
    {
    }
}", @"
public static class C
{
    static void Foo()
    {
        const int x = 0;
        Bar(x);
    }

    public static void Bar(in int p)
    {
    }
}");
    }

#if ROSLYN_5_0
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_RefReceiver_ExtensionBlockMethod()
    {
        await VerifyNoDiagnosticAsync("""
public static class E
{
    extension(ref int s)
    {
        public void Inc() { s++; }
    }
}

public class C
{
    public int M()
    {
        int a = 1;
        a.Inc();
        return a;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_RefReceiver_ExtensionBlockProperty()
    {
        await VerifyNoDiagnosticAsync("""
public static class E
{
    extension(ref int s)
    {
        public int IncP { get { s++; return s; } }
    }
}

public class C
{
    public int M()
    {
        int a = 1;
        int b = a.IncP;
        return a;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task Test_ByValueReceiver_ExtensionBlockMethod()
    {
        await VerifyDiagnosticAndFixAsync("""
public static class E
{
    extension(int s)
    {
        public void Inc() { s++; }
    }
}

public class C
{
    public int M()
    {
        [|int|] a = 1;
        a.Inc();
        return a;
    }
}
""", """
public static class E
{
    extension(int s)
    {
        public void Inc() { s++; }
    }
}

public class C
{
    public int M()
    {
        const int a = 1;
        a.Inc();
        return a;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task TestNoDiagnostic_AssignedExtensionBlockProperty_ValueType()
    {
        await VerifyNoDiagnosticAsync("""
public static class E
{
    extension(int s)
    {
        public int P { get => 0; set { } }
    }
}

public class C
{
    public void M()
    {
        int a = 1;
        a.P = 1;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MarkLocalVariableAsConst)]
    public async Task Test_AssignedExtensionBlockProperty_ReferenceType()
    {
        await VerifyDiagnosticAndFixAsync("""
public static class E
{
    extension(string s)
    {
        public int P { get => 0; set { } }
    }
}

public class C
{
    public void M()
    {
        [|string|] a = "a";
        a.P = 1;
    }
}
""", """
public static class E
{
    extension(string s)
    {
        public int P { get => 0; set { } }
    }
}

public class C
{
    public void M()
    {
        const string a = "a";
        a.P = 1;
    }
}
""");
    }
#endif
}
