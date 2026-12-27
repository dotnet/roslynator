// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.CSharp.CSharp.Analysis;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1268SimplifyNumericComparisonTests : AbstractCSharpDiagnosticVerifier<SimplifyNumericComparisonAnalyzer, BinaryExpressionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.SimplifyNumericComparison;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task Test_LeftSideSubtraction_EqualsZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|(a - b) == 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a == b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task Test_RightSideSubtraction_EqualsZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|0 == (a - b)|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a == b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task Test_LeftSideSubtraction_WithoutParenthesis_EqualsZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|a - b == 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a == b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task Test_LeftSideSubtraction_SubtractionGreaterThanZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|(a - b) > 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a > b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task Test_RightSideSubtraction_SubtractionSmallerThanZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|0 > (a - b)|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a < b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task TestSubtractionLessThanZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|(a - b) < 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a < b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task TestSubtractionGreaterThanOrEqualToZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|(a - b) >= 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a >= b)
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task TestSubtractionLessThanOrEqualToZero()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M(int a, int b)
    {
        if ([|(a - b) <= 0|])
        {
        }
    }
}
", @"
class C
{
    void M(int a, int b)
    {
        if (a <= b)
        {
        }
    }
}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    [InlineData("int", "a - b > 0", "a > b")]
    [InlineData("int?", "a - b > 0", "a > b")]
    [InlineData("short", "a - b > 0", "a > b")]
    [InlineData("byte", "a - b > 0", "a > b")]
    [InlineData("char", "a - b > 0", "a > b")]
    [InlineData("long", "a - b > 0", "a > b")]
    [InlineData("System.IntPtr", "a - b > 0", "a > b")]
    [InlineData("decimal", "a - b > 0", "a > b")]
    [InlineData("System.DayOfWeek", "a - b > 0", "a > b")]
    [InlineData("uint", "a - b == 0", "a == b")]
    [InlineData("ulong", "a - b == 0", "a == b")]
    [InlineData("System.UIntPtr", "a - b == 0", "a == b")]
    public async Task Test_OperandType(string type, string source, string expected)
    {
        await VerifyDiagnosticAndFixAsync($@"
class C
{{
    bool M({type} a, {type} b)
    {{
        return [|{source}|];
    }}
}}
", $@"
class C
{{
    bool M({type} a, {type} b)
    {{
        return {expected};
    }}
}}
");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    [InlineData("uint", "a - b > 0")]
    [InlineData("uint", "a - b >= 0")]
    [InlineData("uint", "0 > a - b")]
    [InlineData("ulong", "a - b > 0")]
    [InlineData("System.UIntPtr", "a - b > 0")]
    [InlineData("float", "a - b == 0")]
    [InlineData("double", "a - b == 0")]
    [InlineData("double", "a - b > 0")]
    [InlineData("int?", "a - b == 0")]
    [InlineData("System.DayOfWeek", "a - 1 == 0")]
    public async Task TestNoDiagnostic_OperandType(string type, string source)
    {
        await VerifyNoDiagnosticAsync($@"
class C
{{
    bool M({type} a, {type} b)
    {{
        return {source};
    }}
}}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task TestNoDiagnostic_UserDefinedOperator()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    public static int operator -(C a, C b) => 0;

    bool M(C a, C b)
    {
        return a - b > 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.SimplifyNumericComparison)]
    public async Task TestNoDiagnostic_UserDefinedConversion()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    public static implicit operator int(C c) => 0;

    bool M(C a, C b, int x)
    {
        return a - b == 0 || a - x == 0 || x - a > 0;
    }
}
");
    }
}
