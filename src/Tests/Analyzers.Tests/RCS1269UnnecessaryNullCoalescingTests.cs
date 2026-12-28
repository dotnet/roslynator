// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1269UnnecessaryNullCoalescingTests : AbstractCSharpDiagnosticVerifier<UnnecessaryNullCoalescingAnalyzer, UnnecessaryNullCoalescingCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UnnecessaryNullCoalescing;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NonNullableParameter()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    C(string[] errors)
    {
        Errors = errors [|?? []|];
    }

    string[] Errors { get; }
}
", @"
#nullable enable

class C
{
    C(string[] errors)
    {
        Errors = errors;
    }

    string[] Errors { get; }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NonNullableField_CoalesceAssignment()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    string _context = "";

    void M(string completionContext)
    {
        _context [|??= completionContext|];
    }
}
""", """
#nullable enable

class C
{
    string _context = "";

    void M(string completionContext)
    {
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NonNullableProperty_CoalesceAssignment()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    string Handler { get; set; } = "";

    void M(C other)
    {
        Handler [|??= other.Handler|];
    }
}
""", """
#nullable enable

class C
{
    string Handler { get; set; } = "";

    void M(C other)
    {
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_LocalInitializedWithParameter()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M(string x)
    {
        string y = x [|?? ""|];
    }
}
""", """
#nullable enable

class C
{
    void M(string x)
    {
        string y = x;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_Expression()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    string M(string x, string y)
    {
        return x [|??= y|];
    }
}
", @"
#nullable enable

class C
{
    string M(string x, string y)
    {
        return x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NullableParameter_AfterNullCheck()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M(string? s)
    {
        if (s is not null)
        {
            string t = s [|?? ""|];
        }
    }
}
""", """
#nullable enable

class C
{
    void M(string? s)
    {
        if (s is not null)
        {
            string t = s;
        }
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NestedCoalesce_EntireChain()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M(string a, string b, string c)
    {
        string x = a [|?? b ?? c|];
    }
}
", @"
#nullable enable

class C
{
    void M(string a, string b, string c)
    {
        string x = a;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_EmbeddedIf()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    string _context = "";

    void M(bool flag, string completionContext)
    {
        if (flag)
            _context [|??= completionContext|];
    }
}
""", """
#nullable enable

class C
{
    string _context = "";

    void M(bool flag, string completionContext)
    {
        if (flag)
        {
        }
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_WithCoalesceRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M(string x, string? a, string b)
    {
        x [|??= a ?? b|];
    }
}
", @"
#nullable enable

class C
{
    void M(string x, string? a, string b)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_ClassConstraint()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M<T>(T x, T y) where T : class
    {
        T z = x [|?? y|];
    }
}
", @"
#nullable enable

class C
{
    void M<T>(T x, T y) where T : class
    {
        T z = x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NullableParameter()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string? x)
    {
        string y = x ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NullableContextOff()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M(string x)
    {
        string y = x ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NullableDisableRegion()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string x)
    {
#nullable disable
        string y = x ?? "";
#nullable restore
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_ProjectLevelNullableEnable()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string x)
    {
        string y = x [|?? ""|];
    }
}
""", """
class C
{
    void M(string x)
    {
        string y = x;
    }
}
""", options: WellKnownCSharpTestOptions.Default_NullableReferenceTypes);
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_StringLiteral()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M()
    {
        string y = "" ?? "a";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_This()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M()
    {
        C y = this ?? this;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ObjectCreation()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M()
    {
        C y = new C() ?? this;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NullableValueType()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M(int? x)
    {
        if (x is not null)
        {
            int y = x ?? 0;
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NullableClassConstraint()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M<T>(T x, T y) where T : class?
    {
        T z = x ?? y;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_Directives()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

class C
{
    void M(string x, string y, string z)
    {
        string a = x ??
#if DEBUG
            y
#else
            z
#endif
            ;
    }
}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("""var x = Old.Get() ?? "";""")]
    [InlineData("""var x = old.P ?? "";""")]
    [InlineData("""old.F ??= "";""")]
    [InlineData("""var x = old.List[0] ?? "";""")]
    [InlineData("""string? s = Old.Get(); var x = s ?? "";""")]
    [InlineData("""var (a, b) = Old.Tuple(); var x = a ?? "";""")]
    [InlineData("""if (Old.Get() is var s) { var x = s ?? ""; }""")]
    [InlineData("""foreach (var s in old.List) { var x = s ?? ""; }""")]
    [InlineData("""var x = from s in old.List select s ?? "";""")]
    [InlineData("""var x = (p.Length switch { 1 => Old.Get(), _ => "" }) ?? "";""")]
    [InlineData("""var x = Id(Old.Get()) ?? "";""")]
    [InlineData("""var x = items[0] ?? "";""")]
    [InlineData("""items[0] ??= "";""")]
    [InlineData("""ref string s = ref items[0]; s ??= "";""")]
    [InlineData("""var x = items.Select(f => f ?? "");""")]
    [InlineData("""string s = null!; s ??= "";""")]
    [InlineData("""p = Old.Get(); var x = p ?? "";""")]
    [InlineData("""p = null!; p ??= "";""")]
    [InlineData("""(p, _) = Old.Tuple(); var x = p ?? "";""")]
    [InlineData("""Old.TryGet(out p); var x = p ?? "";""")]
    [InlineData("""ref string r = ref p; r = null!; var x = p ?? "";""")]
    [InlineData("""n ??= Old.Get(); var x = n ?? "";""")]
    [InlineData("""d ??= ""; var x = d ?? "";""")]
    [InlineData("""o ??= ""; var x = o ?? "";""")]
    [InlineData("""var x = value ?? "";""")]
    public async Task TestNoDiagnostic_ValueNotGuaranteed(string statements)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable disable
using System.Collections.Generic;
using System.Linq;

class Old
{
    public string F;
    public string P { get; set; }
    public List<string> List;
    public static string Get() => null;
    public static (string, string) Tuple() => default;
    public static void TryGet(out string value) => value = null;
}

#nullable enable

class C
{
    T Id<T>(T value) => value;

    void M(Old old, string p, string? n, string[] items, dynamic value, ref string o, string d = null!)
    {
        {{statements}}
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("string _s;")]
    [InlineData("string _s = null!;")]
    [InlineData("string _s = default!;")]
    [InlineData("string _s = Get();")]
    [InlineData("string _s { get; set; }")]
    [InlineData("string _s { get; set; } = null!;")]
    [InlineData("string _s => Get();")]
    [InlineData("string _s; C() { _s = null!; }")]
    public async Task TestNoDiagnostic_MemberWithoutNonNullInitializer(string declaration)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable
#pragma warning disable CS8618

class C
{
    {{declaration}}

    static string Get() => null!;

    string M() => _s ?? "x";
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("""struct S { string _v; public string M() => _v ??= "x"; }""")]
    [InlineData("""struct S { public string P { get; set; } public string M() => P ?? "x"; }""")]
    [InlineData("""struct S(string p) { public string M() => p ?? "x"; }""")]
    [InlineData("""struct S { string _v = "a"; public S() { } public string M() => _v ?? "x"; }""")]
    public async Task TestNoDiagnostic_Struct(string declaration)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable
#pragma warning disable CS8618

{{declaration}}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("a ?? throw new ArgumentNullException(nameof(a))")]
    [InlineData("a ?? b ?? throw new InvalidOperationException()")]
    public async Task TestNoDiagnostic_ThrowExpression(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable
using System;

class C
{
    string M(string a, string b) => {{expression}};
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("var x = s ?? o;")]
    [InlineData("M2(s ?? o);")]
    public async Task TestNoDiagnostic_WiderType(string statement)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable

class C
{
    void M(string s, object o)
    {
        {{statement}}
    }

    void M2(object x) { }
    void M2(string x) { }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("s ?? null")]
    [InlineData("s ?? default(string)")]
    [InlineData("s ?? s")]
    public async Task TestNoDiagnostic_ReportedByRCS1143(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable

class C
{
    string? M(string s) => {{expression}};
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("""Get().P ??= "x";""")]
    [InlineData("""list[i++] ??= "x";""")]
    public async Task TestNoDiagnostic_SideEffect(string statement)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable
using System.Collections.Generic;

class C
{
    public string P { get; set; } = "";

    C Get() => this;

    void M(List<string> list, int i)
    {
        {{statement}}
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ExpressionTree()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable
using System.Linq;

class C
{
    public string Name { get; set; } = "";

    void M(IQueryable<C> q)
    {
        var x = q.Select(f => f.Name ?? "none");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_LabeledStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M(string x)
    {
        goto l;
    l:
        x [|??= "a"|];
    }
}
""", """
#nullable enable

class C
{
    void M(string x)
    {
        goto l;
    l:
        ;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_LocalFunctionReturningValue()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    void M(string x)
    {
        string L() => x [|??= "a"|];
    }
}
""", """
#nullable enable

class C
{
    void M(string x)
    {
        string L() => x;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_CoalesceAssignment_GlobalStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

string s = "";
C.P [|??= "a"|];
s = "b";

class C
{
    public static string P { get; set; } = "";
}
""", """
#nullable enable

string s = "";
s = "b";

class C
{
    public static string P { get; set; } = "";
}
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_DelegateInvocation()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable
using System;

class C
{
    void D(string s) { }

    void M(Action<string> h)
    {
        (h [|?? D|])("a");
    }
}
""", """
#nullable enable
using System;

class C
{
    void D(string s) { }

    void M(Action<string> h)
    {
        h("a");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_Comment()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    string M(string s)
    {
        return s // why
            [|?? "a"|];
    }
}
""", """
#nullable enable

class C
{
    string M(string s)
    {
        return s // why
            ;
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("""void M() => _x [|??= "a"|];""")]
    [InlineData("""void M() { Action a = () => _x [|??= "a"|]; }""")]
    [InlineData("""void M() { Func<Task> a = async () => _x [|??= "a"|]; }""")]
    [InlineData("string P { set => _x [|??= value|]; }")]
    [InlineData("""void M() { for (int i = 0; i < 1; i++, _x [|??= "a"|]) { } }""")]
    public async Task Test_CoalesceAssignment_ValueNotUsed_NoFix(string member)
    {
        await VerifyDiagnosticAndNoFixAsync($$"""
#nullable enable
using System;
using System.Threading.Tasks;

class C
{
    string _x = "";

    {{member}}
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("\"\"")]
    [InlineData("string.Empty")]
    [InlineData("new string(' ', 1)")]
    [InlineData("p")]
    [InlineData("_f")]
    [InlineData("Get()")]
    [InlineData("p.Trim()")]
    [InlineData("this.Get()")]
    [InlineData("string.Concat(p, p)")]
    public async Task Test_Local(string value)
    {
        await VerifyDiagnosticAndFixAsync($$"""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var s = {{value}};
        var x = s [|?? "a"|];
    }
}
""", $$"""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var s = {{value}};
        var x = s;
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("Get()")]
    [InlineData("p.Trim()")]
    [InlineData("p.Trim().ToUpper()")]
    [InlineData("string.Concat(p, p)")]
    public async Task Test_MethodCall(string value)
    {
        await VerifyDiagnosticAndFixAsync($$"""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var x = {{value}} [|?? "a"|];
    }
}
""", $$"""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var x = {{value}};
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_Local_InitializedWithLocal()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var a = p.Trim();
        var b = a;
        var x = b [|?? "a"|];
    }
}
""", """
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        var a = p.Trim();
        var b = a;
        var x = b;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_Local_CoalesceAssignment()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        string? s = p;
        s [|??= "a"|];
        s [|??= "b"|];
    }
}
""", """
#nullable enable
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly string _f = "";

    string Get() => "";
    static C Create() => new C();

    void M(string p, string? n, List<string> list)
    {
        string? s = p;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_Local_TopLevel()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

var s = "";
var x = s [|?? "a"|];
""", """
#nullable enable

var s = "";
var x = s;
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    [InlineData("""var s = ""; s = null!; var x = s ?? "";""")]
    [InlineData("""var s = p; s = n!; var x = s ?? "";""")]
    [InlineData("""string s; s = p; var x = s ?? "";""")]
    [InlineData("""var s = n!; var x = s ?? "";""")]
    [InlineData("""var s = p; ref var r = ref s; r = null!; var x = s ?? "";""")]
    [InlineData("""var s = p; System.Action a = () => s = null!; a(); var x = s ?? "";""")]
    [InlineData("""var s = p; Out(out s); var x = s ?? "";""")]
    [InlineData("""var s = p; (s, _) = (n!, 1); var x = s ?? "";""")]
    [InlineData("""var s = list[0]; var x = s ?? "";""")]
    [InlineData("""var s = list.First(); var x = s ?? "";""")]
    [InlineData("""var x = list.First() ?? "";""")]
    [InlineData("""var x = Id(n!) ?? "";""")]
    [InlineData("""var x = func() ?? "";""")]
    [InlineData("""var x = func.Invoke() ?? "";""")]
    [InlineData("""var x = p.ToString().Clone() as string ?? "";""")]
    [InlineData("""var x = MaybeNull() ?? "";""")]
    [InlineData("Converted c = p; var x = c ?? new Converted();")]
    public async Task TestNoDiagnostic_Local(string statements)
    {
        await VerifyNoDiagnosticAsync($$"""
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

class Converted
{
    public static implicit operator Converted(string value) => null!;
}

class C
{
    T Id<T>(T value) => value;

    [return: MaybeNull]
    string MaybeNull() => null;

    void Out(out string value) => value = null!;

    void M(string p, string? n, List<string> list, Func<string> func)
    {
        {{statements}}
    }
}
""");
    }
}
