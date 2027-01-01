// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1128UseCoalesceExpressionTests : AbstractCSharpDiagnosticVerifier<UseCoalesceExpressionAnalyzer, UseCoalesceExpressionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UseCoalesceExpression;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string s)
    {
        [|string x = s;|]

        if (x == null)
        {
            x = (true) ? "a" : "b";
        }
    }
}
""", """
class C
{
    void M(string s)
    {
        string x = s ?? ((true) ? "a" : "b");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement_IsNull()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string s)
    {
        [|string x = s;|]

        if (x is null)
        {
            x = (true) ? "a" : "b";
        }
    }
}
""", """
class C
{
    void M(string s)
    {
        string x = s ?? ((true) ? "a" : "b");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement_WithComments()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string s)
    {
        [|string x = s;|]

        // a
        if (x == null)
        {
            // b
            x = (true) ? "a" : "b";
        }
    }
}
""", """
class C
{
    void M(string s)
    {
        string x = s ?? ((true) ? "a" : "b");

        // a
           
        
            // b
                  
        
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement_EmbeddedStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string s)
    {
        [|string x = s;|]

        if (x == null)
            x = "";
    }
}
""", """
class C
{
    void M(string s)
    {
        string x = s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement_CastExpression()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C : B
{
    void M(C c)
    {
        [|B b = c;|]

        if (b == null)
        {
            b = default(C);
        }
    }
}

class B { }
", @"
class C : B
{
    void M(C c)
    {
        B b = c ?? (B)default(C);
    }
}

class B { }
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_SimpleAssignmentStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string s, string x)
    {
        [|x = "";|]

        if (x == null)
        {
            x = (true) ? "a" : "b";
        }
    }
}
""", """
class C
{
    void M(string s, string x)
    {
        x = "" ?? ((true) ? "a" : "b");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_SimpleAssignmentStatement_CastExpression()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C : B
{
    void M(C c, B b)
    {
        [|b = c;|]

        if (b == null)
        {
            b = default(C);
        }
    }
}

class B { }
", @"
class C : B
{
    void M(C c, B b)
    {
        b = c ?? (B)default(C);
    }
}

class B { }
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_IfStatement_Nullable()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int? i)
    {
        [|int? x = i;|]

        if (x == null)
        {
            x = (true) ? 1 : 2;
        }
    }
}
", @"
class C
{
    void M(int? i)
    {
        int? x = i ?? (int?)((true) ? 1 : 2);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_IfStatement_Nullable_NotHasValue()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int? i)
    {
        [|int? x = i;|]

        if (!x.HasValue)
        {
            x = (true) ? 1 : 2;
        }
    }
}
", @"
class C
{
    void M(int? i)
    {
        int? x = i ?? (int?)((true) ? 1 : 2);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_LocalDeclarationStatement_Nullable()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int? i)
    {
        [|int? x = i;|]

        if (x == null)
        {
            x = (true) ? 1 : 2;
        }
    }
}
", @"
class C
{
    void M(int? i)
    {
        int? x = i ?? (int?)((true) ? 1 : 2);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_SimpleAssignmentStatement_Nullable()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int? i, int? x)
    {
        [|x = i;|]

        if (x == null)
        {
            x = (true) ? 1 : 2;
        }
    }
}
", @"
class C
{
    void M(int? i, int? x)
    {
        x = i ?? (int?)((true) ? 1 : 2);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task Test_NullableReferenceType()
    {
        await VerifyDiagnosticAndFixAsync("""
#nullable enable

public class C
{
    public void M()
    {
        [|var s = GetValue();|]
        if (s is null)
        {
            s = new string(' ', 1);
        }
    }

    string? GetValue() => "";
}
""", """
#nullable enable

public class C
{
    public void M()
    {
        var s = GetValue() ?? new string(' ', 1);
    }

    string? GetValue() => "";
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task TestNoDiagnostic_NotEqualsToNull()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        string x = "";

        if (x != null)
            x = "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task TestNoDiagnostic_NotIsNull()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        string x = "";

        if (!(x is null))
            x = "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task TestNoDiagnostic_HasValue()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M()
    {
        int? x = 0;

        if (x.HasValue)
            x = 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task TestNoDiagnostic_RefType()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

class C
{
    void M()
    {
        ref object x = ref GetRef();

        if (x == null)
            x = new object();
    }

    private ref object GetRef()
    {
        throw new NotImplementedException();
    }
}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    [InlineData("R", "x == null")]
    [InlineData("DateTime?", "x == null")]
    [InlineData("C", "x is null")]
    public async Task Test_NullComparisonWithoutOverloadedOperator(string type, string condition)
    {
        await VerifyDiagnosticAndFixAsync($$"""
using System;

record R(string P);

class C
{
    void M({{type}} a, {{type}} b)
    {
        [|{{type}} x = a;|]

        if ({{condition}})
            x = b;
    }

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
    void M({{type}} a, {{type}} b)
    {
        {{type}} x = a ?? b;
    }

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}

namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    [InlineData("C", "x == null")]
    [InlineData("C", "null == x")]
    [InlineData("dynamic", "x == null")]
    public async Task TestNoDiagnostic_OverloadedNullComparison(string type, string condition)
    {
        await VerifyNoDiagnosticAsync($$"""
class C
{
    void M({{type}} a, {{type}} b)
    {
        {{type}} x = a;

        if ({{condition}})
            x = b;
    }

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseCoalesceExpression)]
    public async Task TestNoDiagnostic_OverloadedNullableComparison()
    {
        await VerifyNoDiagnosticAsync("""
struct S
{
    void M(S? a, S? b)
    {
        S? x = a;

        if (x == null)
            x = b;
    }

    public static bool operator ==(S? left, S? right) => true;
    public static bool operator !=(S? left, S? right) => false;

    public override bool Equals(object obj) => obj is S;
    public override int GetHashCode() => 0;
}
""");
    }
}
