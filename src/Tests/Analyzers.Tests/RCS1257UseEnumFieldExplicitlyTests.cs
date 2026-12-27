// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1257UseEnumFieldExplicitlyTests : AbstractCSharpDiagnosticVerifier<UseEnumFieldExplicitlyAnalyzer, CastExpressionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UseEnumFieldExplicitly;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = [|(RegexOptions)1|];
    }
}
", @"
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = RegexOptions.IgnoreCase;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = [|(RegexOptions)7|];
    }
}
", @"
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.ExplicitCapture;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags_SByte()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M()
    {
        var enumValue = [|(TestEnum)2|];
    }
}

enum TestEnum : sbyte
{
    Foo, Bar, Baz
}
", @"
class C
{
    void M()
    {
        var enumValue = TestEnum.Baz;
    }
}

enum TestEnum : sbyte
{
    Foo, Bar, Baz
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task TestNoDiagnostic_UndefinedValue()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = (Foo)17;
    }
}

[System.Flags]
enum Foo
{
    None = 0,
    A = 1,
    B = 2,
    C = 4,
    D = 8,
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task TestNoDiagnostic_ZeroNotDefined()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M()
    {
        var x = (E)0;
    }
}

[System.Flags]
enum E
{
    A = 1,
    B = 2,
}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    [InlineData("[|(E)0|]", "E.None")]
    [InlineData("[|(E)5|]", "E.AC")]
    [InlineData("[|(E)3|] & e", "(E.A | E.B) & e")]
    [InlineData("~[|(E)3|]", "~(E.A | E.B)")]
    [InlineData("[|(E)3|]", "E.A | E.B")]
    [InlineData("[|(E)3|] | e", "E.A | E.B | e")]
    public async Task Test_Flags_Expression(string expression, string expectedExpression)
    {
        await VerifyDiagnosticAndFixAsync($$"""
class C
{
    object M(E e) => {{expression}};
}

[System.Flags]
enum E
{
    All = -1,
    None = 0,
    A = 1,
    B = 2,
    AC = 5,
}
""", $$"""
class C
{
    object M(E e) => {{expectedExpression}};
}

[System.Flags]
enum E
{
    All = -1,
    None = 0,
    A = 1,
    B = 2,
    AC = 5,
}
""");
    }
}
