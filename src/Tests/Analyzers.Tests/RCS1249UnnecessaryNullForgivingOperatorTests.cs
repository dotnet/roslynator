// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1249UnnecessaryNullForgivingOperatorTests : AbstractCSharpDiagnosticVerifier<UnnecessaryNullForgivingOperatorAnalyzer, TokenCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UnnecessaryNullForgivingOperator;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Property()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    string? P { get; set; } [|= null!|]; //x
}
", @"
#nullable enable

class C
{
    string? P { get; set; } //x
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Property_DefaultLiteral()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    string? P { get; set; } [|= default!|];
}
", @"
#nullable enable

class C
{
    string? P { get; set; }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Property_DefaultExpression()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    string? P { get; set; } [|= default(string)!|];
}
", @"
#nullable enable

class C
{
    string? P { get; set; }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Field()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    private string? F [|= null!|]; //x
}
", @"
#nullable enable

class C
{
    private string? F; //x
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_LocalVariable()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M()
    {
        string? s = null[|!|]; //x
    }
}
", @"
#nullable enable

class C
{
    void M()
    {
        string? s = null; //x
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Argument()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M(string? p)
    {
        string? s = null;

        M(s[|!|]);
    }
}
", @"
#nullable enable

class C
{
    void M(string? p)
    {
        string? s = null;

        M(s);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_Argument()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M(string p)
    {
        string? s = null;

        M(s!);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_MaybeNullWhenAttribute()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

using System.Diagnostics.CodeAnalysis;

class C
{
    void M()
    {
        var x = new C();

        M2(x!);
    }

    public bool M2([MaybeNullWhen(true)] C? p)
    {
        return false;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_NonNullMember()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Collections.Generic;
using System.Reflection;

class C
{
    private readonly FieldInfo _field = typeof(C).GetFields()[0];

    void M(Stack<string> stack, object instance)
    {
        var name = typeof(C).Assembly[|!|].GetName()[|!|].Name;
        var length = stack.Peek()[|!|].Length;
        var value = _field[|!|].GetValue(instance);
    }
}
""", """
#nullable enable

using System.Collections.Generic;
using System.Reflection;

class C
{
    private readonly FieldInfo _field = typeof(C).GetFields()[0];

    void M(Stack<string> stack, object instance)
    {
        var name = typeof(C).Assembly.GetName().Name;
        var length = stack.Peek().Length;
        var value = _field.GetValue(instance);
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_GenericMethodReturningNonNull()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System;

class C
{
    T GetState<T>(string key) => throw new Exception();

    Func<C, Version> M() => c => c.GetState<Version>("a")[|!|];
}
""", """
#nullable enable

using System;

class C
{
    T GetState<T>(string key) => throw new Exception();

    Func<C, Version> M() => c => c.GetState<Version>("a");
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_TryPop_ReturnedAsInterface()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Collections.Generic;
using System.Reflection;

class C
{
    IList<FieldInfo> M(Stack<List<FieldInfo>> stack)
    {
        List<FieldInfo>? list;

        while (!stack.TryPop(out list))
        {
        }

        return list[|!|];
    }
}
""", """
#nullable enable

using System.Collections.Generic;
using System.Reflection;

class C
{
    IList<FieldInfo> M(Stack<List<FieldInfo>> stack)
    {
        List<FieldInfo>? list;

        while (!stack.TryPop(out list))
        {
        }

        return list;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_NullCheck()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    int M(string? s)
    {
        if (s is null)
            return 0;

        return s[|!|].Length;
    }
}
""", """
#nullable enable

class C
{
    int M(string? s)
    {
        if (s is null)
            return 0;

        return s.Length;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_NonNullValue()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Collections.Generic;

class C
{
    private string _f = "a"[|!|];

    string P { get; } = "a"[|!|];

    string M(string p)
    {
        const string? x = "a"[|!|];
        List<string> list = new(1)[|!|];

        _f = p[|!|];
        M(p[|!|]);

        return p[|!|];
    }
}
""", """
#nullable enable

using System.Collections.Generic;

class C
{
    private string _f = "a";

    string P { get; } = "a";

    string M(string p)
    {
        const string? x = "a";
        List<string> list = new(1);

        _f = p;
        M(p);

        return p;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Receiver_NestedNullability()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Collections.Generic;

class C
{
    int M(List<string?> list, string?[] array)
    {
        var x = array[|!|][0];

        return list[|!|].Count;
    }
}
""", """
#nullable enable

using System.Collections.Generic;

class C
{
    int M(List<string?> list, string?[] array)
    {
        var x = array[0];

        return list.Count;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_Await_NotLeftmost()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Threading.Tasks;

class C
{
    Task M2(int value) => Task.CompletedTask;

    async Task M(string s)
    {
        await M2(s[|!|].Length);
    }
}
""", """
#nullable enable

using System.Threading.Tasks;

class C
{
    Task M2(int value) => Task.CompletedTask;

    async Task M(string s)
    {
        await M2(s.Length);
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_MaybeNull()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    string? P => null;

    string M(string? p) => p!;

    int M2(string? p) => p!.Length;

    string M3() => default(string)!;

    int M4() => P!.Length;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_NestedNullability()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

class ListOfNullable : List<string?>
{
}

class Outer<T>
{
    public class Inner
    {
    }
}

class C
{
    List<string> M1() => new List<string?>()!;

    List<string> M2()
    {
        List<string?> q = new();
        return q!;
    }

    Task<string> M3() => Task.FromResult<string?>("x")!;

    List<string?> M4(List<string> p) => p!;

    void M5(List<string?> p1, List<string> p2) => M5(p1, p1!);

    List<string> M6(ListOfNullable p) => p!;

    string[] M7(string?[] p) => p!;

    (string, string) M8((string?, string) p) => p!;

    Action<string?> M9(Action<string> p) => p!;

    List<string?> M10(List<string?> p)
    {
        List<string?> x = new();
        List<string> y = p!;
        return x;
    }

    Outer<string>.Inner M11(Outer<string?>.Inner p) => p!;

    List<(string, int)> M12(List<(string?, int)> p) => p!;

    KeyValuePair<string, int>[] M13(KeyValuePair<string?, int>[] p) => p!;

    void M14(string? p)
    {
        var x = new { P = "" };
        x = new { P = p }!;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_ConditionalAccess()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    C? P => null;

    string? S => null;

    int? M(C? p) => p?.S!.Length;

    int? M2(C? p) => p?.P!.S!.Length;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_Await()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Collections.Generic;
using System.Threading.Tasks;

class C
{
    private C? _f;

    IAsyncEnumerable<int> Items => null!;

    Task<C> GetAsync() => Task.FromResult(this);

    async Task M(C? p, C? p2, C? p3, C? p4, C? p5)
    {
        await _f!.GetAsync();
        await p!.GetAsync().ConfigureAwait(false);
        await (await p2!.GetAsync()).GetAsync();
        await (p3!).GetAsync();
        await (p5!.GetAsync());

        await foreach (int item in p4!.Items)
        {
        }
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_DeconstructionAndCompoundAssignment()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Collections.Generic;

class C
{
    (int, int) Pair => default;

    List<(int, int)> Pairs => new();

    C Value { get; set; } = null!;

    public static C operator +(C left, C right) => left;

    void M(C? p, C? p2, C? p3, C? p4, C? p5)
    {
        (int a, int b) = p!.Pair;
        var (c, d) = p2!.Pair;

        foreach (var (e, f) in p3!.Pairs)
        {
        }

        p4!.Value += p5!.Value;
    }
}
""");
    }

#if ROSLYN_TEST_4_8_OR_GREATER
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_SpreadElement()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Collections.Generic;

class C
{
    List<int> Items => new();

    List<int> M(C? p) => [.. p!.Items];
}
""");
    }
#endif

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_RefOrOut()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M()
    {
        string x = "";
        string? y = "";

        M2(ref x!);
        M3(out x!);

        ref string z = ref y!;
    }

    void M2<T>(ref T p)
    {
    }

    void M3<T>(out T p) => throw null!;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_UserDefinedConversion()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class A
{
    public static implicit operator string?(A a) => null;
}

class C
{
    string M(A a) => a!;

    string M2(A a) => (string)a!;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_ExtensionMethodReceiver()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Collections.Generic;

static class E
{
    public static void M(this List<string> p)
    {
    }
}

class C
{
    void M(List<string?> p)
    {
        p!.M();
    }
}
""");
    }

#if ROSLYN_TEST_4_14_OR_GREATER
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_ExtensionBlockReceiver()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Collections.Generic;

static class E
{
    extension(List<string> p)
    {
        public int P => 0;
    }
}

class C
{
    int M(List<string?> p) => p!.P;
}
""");
    }
#endif

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_SwitchOnValue()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    int M(string p)
    {
        switch (p!)
        {
            case null:
                return p.Length;
            default:
                return 0;
        }
    }

    int M2(string p) => p! switch { null => p.Length, _ => 0 };

    int M3(string p) => (p!, 1) switch { (null, _) => p.Length, _ => 0 };
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_SwitchStatementWhenClause()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    C? Y = null;
    string X = "";

    void M(object o)
    {
        switch (o)
        {
            case C c2 when c2.Y!.X == "":
                break;
        }

        switch (o)
        {
            case C c3 when Use(c3.Y!):
                break;
        }
    }

    static bool Use(C c) => true;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_SwitchExpression()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class A
{
}

class B1 : A
{
}

class B2 : A
{
}

class C
{
    A M(int p) => (p switch { 1 => new B1(), _ => new B2() })!;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_PatternVariable()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    string M(object p) => (p is string s ? s : null)!;

    int M2(object p) => (p is string s ? s : null)!.Length;

    string M3(object p) => M4(p is string s && s.Length > 0)!;

    string? M4(bool p) => null;

    string M5((string?, string?) p) => (p is var (x, y) ? x : null)!;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_ReturnValueNotNullIfNotNull_NonNullArgument()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

using System.Diagnostics.CodeAnalysis;

class C
{
    [return: NotNullIfNotNull("p")]
    static string? M(string? p) => p;

    int M2(string p) => M(p[|!|]).Length;

    int M3(string p) => this.E(p[|!|]).Length;
}

static class E1
{
    [return: NotNullIfNotNull("p")]
    public static string? E(this C c, string? p) => p;
}
""", """
#nullable enable

using System.Diagnostics.CodeAnalysis;

class C
{
    [return: NotNullIfNotNull("p")]
    static string? M(string? p) => p;

    int M2(string p) => M(p).Length;

    int M3(string p) => this.E(p).Length;
}

static class E1
{
    [return: NotNullIfNotNull("p")]
    public static string? E(this C c, string? p) => p;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_ReturnValueNotNullIfNotNull()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

using System.Diagnostics.CodeAnalysis;

class C
{
    [return: NotNullIfNotNull("p")]
    static string? M(string? p) => p;

    int M2(string? p) => M(p!).Length;

    int M3(string? p) => this.E(p!).Length;
}

static class E1
{
    [return: NotNullIfNotNull("p")]
    public static string? E(this C c, string? p) => p;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_NullableDisabled()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable

class C
{
    string M(string p) => p!;

    int M2(string p) => p!.Length;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task TestNoDiagnostic_StackAlloc()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    int M()
    {
        var x = stackalloc int[1]!;
        var y = stackalloc[] { 1 }!;

        return x.Length + y.Length;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullForgivingOperator)]
    public async Task Test_NonNullArgument_NullableParameter()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M(string? p) => M("a"[|!|]);
}
""", """
#nullable enable

class C
{
    void M(string? p) => M("a");
}
""");
    }
}
