// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1084UseCoalesceExpressionInsteadOfConditionalExpressionTests : AbstractCSharpDiagnosticVerifier<SimplifyNullCheckAnalyzer, ConditionalExpressionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UseCoalesceExpressionInsteadOfConditionalExpression;

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    [InlineData("s != null ? s : \"\"", "s ?? \"\"")]
    [InlineData("s == null ? \"\" : s", "s ?? \"\"")]
    [InlineData("(s != null) ? (s) : (\"\")", "s ?? \"\"")]
    [InlineData("(s == null) ? (\"\") : (s)", "s ?? \"\"")]
    public async Task Test_ReferenceType(string source, string expected)
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M()
    {
        string s = null;

        s = [||];
    }
}
", source, expected);
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task Test_PolymorphicType_WithNullable()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable
class C
{
    private interface IBase { }

    private class A: IBase  { }
    
    private class B: IBase { }
    

    void M()
    {
        A? a = null;

        IBase c = [|a != null ? a : new B()|];
    }
}
", @"
#nullable enable
class C
{
    private interface IBase { }

    private class A: IBase  { }
    
    private class B: IBase { }
    

    void M()
    {
        A? a = null;

        IBase c = (IBase?)a ?? new B();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task Test_PolymorphicType()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private interface IBase { }

    private class A: IBase  { }
    
    private class B: IBase { }
    

    void M()
    {
        A a = null;

        IBase c = [|a != null ? a : new B()|];
    }
}
", @"
class C
{
    private interface IBase { }

    private class A: IBase  { }
    
    private class B: IBase { }
    

    void M()
    {
        A a = null;

        IBase c = (IBase)a ?? new B();
    }
}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    [InlineData("(ni != null) ? ni.Value : 1", "ni ?? 1")]
    [InlineData("(ni == null) ? 1 : ni.Value", "ni ?? 1")]
    [InlineData("(ni.HasValue) ? ni.Value : 1", "ni ?? 1")]
    [InlineData("(!ni.HasValue) ? 1 : ni.Value", "ni ?? 1")]
    public async Task Test_ValueType(string source, string expected)
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M()
    {
        int i = 0;
        int? ni = null;

        i = [||];
    }
}
", source, expected);
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    [InlineData("int? x = [||];", "n != null ? n : 0", "n ?? 0")]
    [InlineData("var x = [||];", "n.HasValue ? n : 0", "n ?? 0")]
    [InlineData("int? x = [||];", "n.HasValue ? n : default", "n ?? default(int?)")]
    [InlineData("int? x = [||];", "s.HasValue ? s : n", "(int?)s ?? n")]
    [InlineData("long? x = [||];", "n.HasValue ? n : u", "(long?)n ?? u")]
    [InlineData("string? x = [||];", "a != null ? a : null", "a ?? null")]
    [InlineData("object? x = [||];", "a != null ? a : o", "(object?)a ?? o")]
    public async Task Test_NullableEnabled(string statement, string source, string expected)
    {
        await VerifyDiagnosticAndFixAsync($$"""
#nullable enable

class C
{
    void M(int? n, short? s, uint u, string? a, object? o)
    {
        {{statement}}
    }
}
""", source, expected);
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task Test_NullableValueType_DefaultLiteral()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    int? M(int? n) => [|n.HasValue ? n : default|];
}
", @"
class C
{
    int? M(int? n) => n ?? default(int?);
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task TestNoDiagnostic()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    public unsafe void M()
    {
        string s = "";

        s = (s != null) ? "" : s;
        s = (s == null) ? s : "";
    }
}
""", options: Options.WithAllowUnsafe(true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task TestNoDiagnostic_Pointer()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    public unsafe void M()
    {
        int* i = null;

        i = (i == null) ? default(int*) : i;
        i = (i != null) ? i : default(int*);
    }
}
", options: Options.WithAllowUnsafe(true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task TestNoDiagnostic_DefaultOfTEqualsToNull()
    {
        await VerifyNoDiagnosticAsync("""
using System;

class C
{
    T M<T>()
    {
        return default(T) == null ? (T)Convert.ChangeType("", typeof(T)) : default(T);
    }
}
""", options: Options.WithAllowUnsafe(true));
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    [InlineData("R", "(x != null) ? x : y", "x ?? y")]
    [InlineData("DateTime?", "(x != null) ? x : y", "x ?? y")]
    [InlineData("C", "(x is not null) ? x : y", "x ?? y")]
    public async Task Test_NullComparisonWithoutOverloadedOperator(string parameterType, string expression, string expected)
    {
        await VerifyDiagnosticAndFixAsync($$"""
using System;

record R(string P);

class C
{
    object M({{parameterType}} x, {{parameterType}} y) => [|{{expression}}|];

    public string P => null;

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}

namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
""", $$"""
using System;

record R(string P);

class C
{
    object M({{parameterType}} x, {{parameterType}} y) => {{expected}};

    public string P => null;

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}

namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    [InlineData("C", "(x != null) ? x : y")]
    [InlineData("C", "(x == null) ? y : x")]
    [InlineData("C", "(null != x) ? x : y")]
    [InlineData("dynamic", "(x != null) ? x : y")]
    public async Task TestNoDiagnostic_OverloadedNullComparison(string parameterType, string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
class C
{
    object M({{parameterType}} x, {{parameterType}} y) => {{expression}};

    public string P => null;

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpressionInsteadOfConditionalExpression)]
    public async Task TestNoDiagnostic_OverloadedNullableComparison()
    {
        await VerifyNoDiagnosticAsync("""
struct S
{
    object M(S? x, S y) => (x != null) ? x.Value : y;

    public string P => null;

    public static bool operator ==(S? left, S? right) => true;
    public static bool operator !=(S? left, S? right) => false;

    public override bool Equals(object obj) => obj is S;
    public override int GetHashCode() => 0;
}
""");
    }
}
