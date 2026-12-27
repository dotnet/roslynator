// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1014UseExplicitlyTypedArrayOrViceVersaTests : AbstractCSharpDiagnosticVerifier<UseExplicitlyOrImplicitlyTypedArrayAnalyzer, UseExplicitlyOrImplicitlyTypedArrayCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UseExplicitlyOrImplicitlyTypedArray;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M()
    {
        var x = [|new[]|] { "" };
    }
}
""", """
class C
{
    void M()
    {
        var x = new string[] { "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_TypeIsObvious()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private object[] f = new [|string|][] { string.Empty };
}
", @"
class C
{
    private object[] f = new[] { string.Empty };
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_TypeIsObvious_ToCollectionExpression()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private object[] f = new [|string|][] { string.Empty };
}
", @"
class C
{
    private object[] f = [string.Empty];
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_TypeIsNotObvious()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void M()
    {
        var x = [|new[]|] { M2() };
    }

    string M2() => null;
}
", @"
class C
{
    void M()
    {
        var x = new string[] { M2() };
    }

    string M2() => null;
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_NestedArray()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    string[][] _f = [|new[]|]
    {
        /**/[|new[]|] { "" },
    };
}
""", """
class C
{
    string[][] _f = new string[][]
    {
        /**/new string[] { "" },
    };
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_UnnecessaryCast()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C : A
{
    void M()
    {
        var x = [|new[]|] { default(B), (A)default(C) };
    }
}

class A
{
}

class B : A
{
}
", @"
class C : A
{
    void M()
    {
        var x = new A[] { default(B), default(C) };
    }
}

class A
{
}

class B : A
{
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_AnonymousType()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        var x = new[] { new { Value = "" } };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_TypeIsObvious()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        var x = new[] { "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_TypeIsObvious_Parse()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        var x = new[] { int.Parse("") };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_TypeIsNotObvious_Parse()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        var x = new int[] { int.Parse(""), C.Parse() };
    }

    private static int Parse()
    {
        return 0;
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_NoInitializer()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M()
    {
        var items = new string[0];
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_AssignmentToObject()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        object o = new[] { ", " };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_ForEachExpression()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M()
    {
        foreach (string item in new[] { ", " })
        {
        }
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_ExplicitToCollectionExpression_ImplicitStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string[] arr)
    {
        arr = new [|string|][] { "" };
    }
}
""", """
class C
{
    void M(string[] arr)
    {
        arr = [""];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_ExplicitToCollectionExpression_ImplicitStyle_WithComments()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string[] arr)
    {
        arr = new [|string|][]
        {
            "", // a
            string.Empty // b
        };
    }
}
""", """
class C
{
    void M(string[] arr)
    {
        arr = [
            "", // a
            string.Empty // b
        ];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_ExplicitToCollectionExpression_ImplicitWhenObviousStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    string[] P { get; } = new [|string|][] { "" };
}
""", """
class C
{
    string[] P { get; } = [""];
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_ImplicitToCollectionExpression_ImplicitStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string[] arr)
    {
        arr = [|new[]|] { "" };
    }
}
""", """
class C
{
    void M(string[] arr)
    {
        arr = [""];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_ImplicitToCollectionExpression_ImplicitWhenObviousStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    string[] P { get; } = [|new[]|] { "" };
}
""", """
class C
{
    string[] P { get; } = [""];
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_ImplicitStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string[] arr)
    {
        arr = [|[""]|];
    }
}
""", """
class C
{
    void M(string[] arr)
    {
        arr = new string[] { "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_ImplicitWhenObviousStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    private string _f = "";

    void M(string[] arr)
    {
        arr = [|[_f]|];
    }
}
""", """
class C
{
    private string _f = "";

    void M(string[] arr)
    {
        arr = new string[] { _f };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToImplicit_ImplicitStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    void M(string[] arr)
    {
        arr = [|[""]|];
    }
}
""", """
class C
{
    void M(string[] arr)
    {
        arr = new[] { "" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToImplicit_ImplicitWhenObviousStyle()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    string[] P { get; } = [|[""]|];
}
""", """
class C
{
    string[] P { get; } = new[] { "" };
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToImplicit_ImplicitWhenObviousStyle2()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M(string p1, object p2)
    {
        var nodes = new[] { p1, p2 };
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_NotArray()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
class C
{
    void M(List<string> x)
    {
        x = [];
    }   
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToImplicit_NotArray()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
class C
{
    void M(List<string> x)
    {
        x = [];
    }   
}
", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToImplicit_EmptyArray()
    {
        await VerifyDiagnosticAndFixAsync("""
using System;

class C
{
    void M1()
    {
        string[] values = [|[]|];
    }

    void M2()
    {
        string[] values = [|["a", "b", "c"]|];
    }
}
""", """
using System;

class C
{
    void M1()
    {
        string[] values = Array.Empty<string>();
    }

    void M2()
    {
        string[] values = new[] { "a", "b", "c" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Implicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_EmptyArray()
    {
        await VerifyDiagnosticAndFixAsync("""
using System;

class C
{
    void M1()
    {
        string[] values = [|[]|];
    }

    void M2()
    {
        string[] values = [|["a", "b", "c"]|];
    }
}
""", """
using System;

class C
{
    void M1()
    {
        string[] values = Array.Empty<string>();
    }

    void M2()
    {
        string[] values = new string[] { "a", "b", "c" };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task TestNoDiagnostic_CollectionExpression_ImplicitWhenObviousStyle_PreferCollectionExpression()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = [_f];
    }

    C M2()
    {
        var x = new C { P = [] };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return [_f];
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_ImplicitWhenObviousStyle_OptionNotSet()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = [|[_f]|];
    }

    C M2()
    {
        var x = new C { P = [|[]|] };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return [|[_f]|];
    }
}
""", """
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = new string[] { _f };
    }

    C M2()
    {
        var x = new C { P = System.Array.Empty<string>() };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return new string[] { _f };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_ImplicitWhenObviousStyle_DoNotPreferCollectionExpression()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = [|[_f]|];
    }

    C M2()
    {
        var x = new C { P = [|[]|] };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return [|[_f]|];
    }
}
""", """
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = new string[] { _f };
    }

    C M2()
    {
        var x = new C { P = System.Array.Empty<string>() };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return new string[] { _f };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_ImplicitWhenTypeIsObvious)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, false));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseExplicitlyOrImplicitlyTypedArray)]
    public async Task Test_CollectionExpressionToExplicit_ExplicitStyle_PreferCollectionExpression()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = [|[_f]|];
    }

    C M2()
    {
        var x = new C { P = [|[]|] };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return [|[_f]|];
    }
}
""", """
class C
{
    private string _f = "";

    string[] P { get; set; }

    void M1(C x)
    {
        x.P = new string[] { _f };
    }

    C M2()
    {
        var x = new C { P = System.Array.Empty<string>() };
        return x;
    }

    string[] M3()
    {
        string s = _f;
        return new string[] { _f };
    }
}
""", options: Options.AddConfigOption(ConfigOptionKeys.ArrayCreationTypeStyle, ConfigOptionValues.ArrayCreationTypeStyle_Explicit)
            .AddConfigOption(ConfigOptionKeys.UseCollectionExpression, true));
    }
}
