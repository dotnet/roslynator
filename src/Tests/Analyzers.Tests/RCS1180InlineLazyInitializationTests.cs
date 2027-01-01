// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1180InlineLazyInitializationTests : AbstractCSharpDiagnosticVerifier<UseCoalesceExpressionAnalyzer, StatementCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.InlineLazyInitialization;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
    public async Task Test_If()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        [|if (x == null)
        {
            x = new List<string>();
        }|]

        x.Add("");
    }
}
""", """
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        (x ??= new List<string>()).Add("");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
    public async Task Test_If_WithoutBraces()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        [|if (x == null)
            x = new List<string>();|]

        x.Add("");
    }
}
""", """
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        (x ??= new List<string>()).Add("");
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
    public async Task Test_If_Trivia()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        // a
        [|if (x == null) // b
            x = new List<string>();|] // c

        // d
        x.Add(""); // e
    }
}
""", """
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        // a
        // b
        // c

        // d
        (x ??= new List<string>()).Add(""); // e
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
    public async Task Test_If_CSharp7_3()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        [|if (x == null)
        {
            x = new List<string>();
        }|]

        x.Add("");
    }
}
""", """
using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> x = null;

        M();

        (x ?? (x = new List<string>())).Add("");
    }
}
""", options: WellKnownCSharpTestOptions.Default_CSharp7_3);
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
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
        {{type}} x = a;
        a.ToString();

        [|if ({{condition}})
            x = b;|]

        x.ToString();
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
        {{type}} x = a;
        a.ToString();

        (x ??= b).ToString();
    }

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}

namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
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
        a.ToString();

        if ({{condition}})
            x = b;

        x.ToString();
    }

    public static bool operator ==(C left, C right) => true;
    public static bool operator !=(C left, C right) => false;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);
    public override int GetHashCode() => 0;
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.InlineLazyInitialization)]
    public async Task TestNoDiagnostic_OverloadedNullableComparison()
    {
        await VerifyNoDiagnosticAsync("""
struct S
{
    void M(S? a, S? b)
    {
        S? x = a;
        a.ToString();

        if (x == null)
            x = b;

        x.ToString();
    }

    public static bool operator ==(S? left, S? right) => true;
    public static bool operator !=(S? left, S? right) => false;

    public override bool Equals(object obj) => obj is S;
    public override int GetHashCode() => 0;
}
""");
    }
}
