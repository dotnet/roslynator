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
    public async Task Test_NonNullableLocal()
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
    public async Task Test_NullableLocal_AfterNullCheck()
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
    public async Task Test_NestedCoalesce_OuterOnly()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

class C
{
    void M(string? maybe, string notNull, string extra)
    {
        string x = (maybe ?? notNull) [|?? extra|];
    }
}
", @"
#nullable enable

class C
{
    void M(string? maybe, string notNull, string extra)
    {
        string x = (maybe ?? notNull);
    }
}
");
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

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Method()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string x = Old.Get() ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Property()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string x = old.P ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Field_CoalesceAssignment()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        old.F ??= "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_ArrayElement()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string x = old.Items[0] ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Indexer()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string x = old.List[0] ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Cast()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string x = (string)Old.Get() ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Local()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string? s = Old.Get();
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_VarLocal()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        var s = Old.Get();
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_LocalAssignment()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        string s = "";
        s = Old.Get();
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_OutVariable()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        Old.TryGet(out var s);
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_ForEach()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(Old old)
    {
        foreach (var s in old.List)
        {
            string x = s ?? "";
        }
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_NotAnnotatedCode_Await()
    {
        await VerifyNoDiagnosticAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    async System.Threading.Tasks.Task M(Old old)
    {
        string x = await Old.GetAsync() ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ThrowExpression()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable
using System;

class C
{
    string _s;

    public C(string s)
    {
        _s = s ?? throw new ArgumentNullException(nameof(s));
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ThrowExpression_Chain()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable
using System;

class C
{
    string M(string a, string b) => a ?? b ?? throw new InvalidOperationException();
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_LazyInitialization_Field()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    string _s = null!;

    string S => _s ??= "x";
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_LazyInitialization_Field_Default()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    string _s = default!;

    string S => _s ??= "x";
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_LazyInitialization_Property()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    string _s { get; set; } = null!;

    string S => _s ??= "x";
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_LazyInitialization_Local()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M()
    {
        string s = null!;
        s ??= "x";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_Await()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable
using System.Threading.Tasks;

class C
{
    async Task<string> M(Task<string> t) => await t [|?? ""|];
}
""", """
#nullable enable
using System.Threading.Tasks;

class C
{
    async Task<string> M(Task<string> t) => await t;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_VarLocal_FromAnnotatedMethod()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

class C
{
    string Get() => "";

    void M()
    {
        var s = Get();
        string x = s [|?? ""|];
    }
}
""", """
#nullable enable

class C
{
    string Get() => "";

    void M()
    {
        var s = Get();
        string x = s;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_NestedCoalesce_OuterNotAnnotated()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(string b, string c)
    {
        string x = Old.Get() ?? (b [|?? c|]);
    }
}
""", """
#nullable disable
class Old
{
    public string F;
    public string P { get; set; }
    public string[] Items;
    public System.Collections.Generic.List<string> List;
    public static string Get() => null;
    public static System.Threading.Tasks.Task<string> GetAsync() => null;
    public static void TryGet(out string value) => value = null;
}
#nullable enable

class C
{
    void M(string b, string c)
    {
        string x = Old.Get() ?? (b);
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ArrayElement_CoalesceExpression()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string[] items)
    {
        string x = items[0] ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ArrayElement_CoalesceAssignment()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string[] items)
    {
        items[0] ??= "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ArrayElement_Local()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string[] items)
    {
        string s = items[0];
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task TestNoDiagnostic_ArrayElement_ForEach()
    {
        await VerifyNoDiagnosticAsync("""
#nullable enable

class C
{
    void M(string[] items)
    {
        foreach (string s in items)
        {
            string x = s ?? "";
        }
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UnnecessaryNullCoalescing)]
    public async Task Test_ListElement()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable
using System.Collections.Generic;

class C
{
    void M(List<string> items)
    {
        string x = items[0] [|?? ""|];
    }
}
""", """
#nullable enable
using System.Collections.Generic;

class C
{
    void M(List<string> items)
    {
        string x = items[0];
    }
}
""");
    }
}
