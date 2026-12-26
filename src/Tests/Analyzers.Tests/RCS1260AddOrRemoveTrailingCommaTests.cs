// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1260AddOrRemoveTrailingCommaTests : AbstractCSharpDiagnosticVerifier<AddOrRemoveTrailingCommaAnalyzer, AddOrRemoveTrailingCommaCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.AddOrRemoveTrailingComma;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_EnumDeclaration_Include()
    {
        await VerifyDiagnosticAndFixAsync(@"
enum Foo
{
    A,
    B[||]
}
", @"
enum Foo
{
    A,
    B,
}
", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_EnumDeclaration_Omit()
    {
        await VerifyDiagnosticAndFixAsync(@"
enum Foo
{
    A,
    B[|,|]
}
", @"
enum Foo
{
    A,
    B
}
", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineEnumDeclaration_Include()
    {
        await VerifyDiagnosticAndFixAsync(@"
enum Foo { A, B[||] }
", @"
enum Foo { A, B, }
", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineEnumDeclaration_Omit()
    {
        await VerifyDiagnosticAndFixAsync(@"
enum Foo { A, B[|,|] }
", @"
enum Foo { A, B }
", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineEnumDeclaration_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync(@"
enum Foo { A, B[|,|] }
", @"
enum Foo { A, B }
", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ArrayInitializer_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[]
        {
            "",
            ""[||]
        };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[]
        {
            "",
            "",
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ArrayInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[]
        {
            ""[||]
        };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[]
        {
            "",
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ArrayInitializer_OmitWhenSingleLine2()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[] { ""[|,|] };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[] { "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ArrayInitializer_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[]
        {
            "",
            ""[|,|]
        };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[]
        {
            "",
            ""
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineArrayInitializer_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[] { "", ""[||] };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[] { "", "", };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineArrayInitializer_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[] { "", ""[|,|] };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[] { "", "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineArrayInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var arr = new[] { "", ""[|,|] };
    }
}
""", """
class C
{
    void M()
    {
        var arr = new[] { "", "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_AnonymousObjectCreationExpression_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var obj = new
        {
            A = "",
            B = ""[||]
        };
    }
}
""", """
class C
{
    void M()
    {
        var obj = new
        {
            A = "",
            B = "",
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_AnonymousObjectCreationExpression_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var obj = new
        {
            A = "",
            B = ""[|,|]
        };
    }
}
""", """
class C
{
    void M()
    {
        var obj = new
        {
            A = "",
            B = ""
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineAnonymousObjectCreationExpression_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var obj = new { A = "", B = ""[||] };
    }
}
""", """
class C
{
    void M()
    {
        var obj = new { A = "", B = "", };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineAnonymousObjectCreationExpression_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var obj = new { A = "", B = ""[|,|] };
    }
}
""", """
class C
{
    void M()
    {
        var obj = new { A = "", B = "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SingleLineAnonymousObjectCreationExpression_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var obj = new { A = "", B = ""[|,|] };
    }
}
""", """
class C
{
    void M()
    {
        var obj = new { A = "", B = "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionExpression_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        int[] x = [1, 2, 3[||]];
    }
}
""", """
     class C
     {
         void M()
         {
             int[] x = [1, 2, 3,];
         }
     }
     """, options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionExpression_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        int[] x = [1, 2, 3[|,|]];
    }
}
""", """
class C
{
    void M()
    {
        int[] x = [1, 2, 3];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionExpression_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        int[] x = [1, 2, 3[|,|]];
    }
}
""", """
     class C
     {
         void M()
         {
             int[] x = [1, 2, 3];
         }
     }
     """, options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SwitchExpression_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(int p)
    {
        var x = p switch
        {
            1 => "foo",
            _ => "bar"[||]
        };
    }
}
""", """
class C
{
    void M(int p)
    {
        var x = p switch
        {
            1 => "foo",
            _ => "bar",
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SwitchExpression_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(int p)
    {
        var x = p switch
        {
            1 => "foo",
            _ => "bar"[|,|]
        };
    }
}
""", """
class C
{
    void M(int p)
    {
        var x = p switch
        {
            1 => "foo",
            _ => "bar"
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_PatternMatching_Include()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public int P1 { get; set; }
    public int P2 { get; set; }

    void M(C p)
    {
        if (p is { P1: 1, P2: 2[||] })
        {
        }
    }
}
""", """
class C
{
    public int P1 { get; set; }
    public int P2 { get; set; }

    void M(C p)
    {
        if (p is { P1: 1, P2: 2, })
        {
        }
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Include));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_PatternMatching_Omit()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public int P1 { get; set; }
    public int P2 { get; set; }

    void M(C p)
    {
        if (p is { P1: 1, P2: 2[|,|] })
        {
        }
    }
}
""", """
     class C
     {
         public int P1 { get; set; }
         public int P2 { get; set; }
     
         void M(C p)
         {
             if (p is { P1: 1, P2: 2 })
             {
             }
         }
     }
     """, options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_Omit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ObjectInitializer_NestedObjectInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new C()
        {
            P = new C() { Value = 1 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new C()
        {
            P = new C() { Value = 1 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ObjectInitializer_NestedEmptyObjectInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new C()
        {
            P = new C() { }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new C()
        {
            P = new C() { },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionInitializer_NestedObjectInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new System.Collections.Generic.List<C>()
        {
            new C() { Value = 1 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new System.Collections.Generic.List<C>()
        {
            new C() { Value = 1 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_ArrayInitializer_NestedArrayInitializer_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new[]
        {
            new[] { 1 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new[]
        {
            new[] { 1 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_AnonymousObjectCreationExpression_NestedAnonymousObject_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new
        {
            A = new { B = 1 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = new
        {
            A = new { B = 1 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionExpression_NestedCollectionExpression_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        int[][] x =
        [
            [1][||]
        ];
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        int[][] x =
        [
            [1],
        ];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_CollectionExpression_NestedEmptyCollectionExpression_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        int[][] x =
        [
            [][||]
        ];
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        int[][] x =
        [
            [],
        ];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_SwitchExpression_NestedSwitchExpression_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = p.Value switch
        {
            1 => 1,
            _ => p.P.Value switch { 1 => 1, _ => 2 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = p.Value switch
        {
            1 => 1,
            _ => p.P.Value switch { 1 => 1, _ => 2 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task Test_PropertyPattern_NestedPropertyPattern_OmitWhenSingleLine()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = p is
        {
            P: { Value: 1 }[||]
        };
    }
}
""", """
class C
{
    public C P { get; set; }
    public int Value { get; set; }

    void M(C p)
    {
        var x = p is
        {
            P: { Value: 1 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task TestNoDiagnostic_ObjectInitializer_OmitWhenSingleLine_SingleProperty()
    {
        await VerifyNoDiagnosticAsync("""
class Object
{
    public string Property1 { get; set; }
}

class C
{
    void M()
    {
        var value = new Object
        {
            Property1 = "Value",
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddOrRemoveTrailingComma)]
    public async Task TestNoDiagnostic_CollectionInitializer_OmitWhenSingleLine_SingleElement()
    {
        await VerifyNoDiagnosticAsync("""
using System.Collections.Generic;

class C
{
    void M()
    {
        var dict = new Dictionary<int, int>
        {
            { 1, 2 },
        };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.TrailingCommaStyle, ConfigOptionValues.TrailingCommaStyle_OmitWhenSingleLine));
    }
}
