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

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags_Zero_RegexOptions()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = [|(RegexOptions)0|];
    }
}
""", """
using System.Text.RegularExpressions;

class C
{
    void M()
    {
        var x = RegexOptions.None;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags_Zero()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var x = [|(E)0|];
    }
}

[System.Flags]
enum E
{
    None = 0,
    A = 1,
    B = 2,
}
""", """
class C
{
    void M()
    {
        var x = E.None;
    }
}

[System.Flags]
enum E
{
    None = 0,
    A = 1,
    B = 2,
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags_Zero_NegativeField()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var x = [|(E)0|];
    }
}

[System.Flags]
enum E
{
    All = -1,
    None = 0,
    A = 1,
}
""", """
class C
{
    void M()
    {
        var x = E.None;
    }
}

[System.Flags]
enum E
{
    All = -1,
    None = 0,
    A = 1,
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseEnumFieldExplicitly)]
    public async Task Test_Flags_CompositeFieldWithoutFieldForEachFlag()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var x = [|(E)3|];
    }
}

[System.Flags]
enum E
{
    None = 0,
    A = 1,
    AB = 3,
}
""", """
class C
{
    void M()
    {
        var x = E.AB;
    }
}

[System.Flags]
enum E
{
    None = 0,
    A = 1,
    AB = 3,
}
""");
    }
}
