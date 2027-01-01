// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.Formatting.CodeFixes.CSharp;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

public class RCS0054FixFormattingOfCallChainTests : AbstractCSharpDiagnosticVerifier<FixFormattingOfCallChainAnalyzer, FixFormattingOfCallChainCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.FixFormattingOfCallChain;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_WrongIndentation()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M().M()
        .M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M().M()
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_WrongIndentation_NullConditionalOperator()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M().M()
        ?.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M().M()
            ?.M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_NoIndentation()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_NoIndentation_EmptyLineBetween()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_WrapAndIndent()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
            .M()?.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M()?
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_WrapAndIndent_NullConditionalOperator_NewLineBefore()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
            .M()?.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M()
            ?.M();
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.NullConditionalOperatorNewLine, "before"));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_WrapAndIndent_NullConditionalOperator_NewLineAfter()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
            .M()?.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M()?
            .M();
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.NullConditionalOperatorNewLine, "after"));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_EmptyLineBetween()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
    
.M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_CommentBetween()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return [|x.M()
        // x
        .M()|];
    }
}
", @"
class C
{
    C M() 
    {
        var x = new C();

        return x.M()
        // x
            .M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_Invocation_IndentationsDiffer()
    {
        await VerifyDiagnosticAndFixAsync("""
class C
{
    C M(string s) 
    {
        var x = new C();

        return [|x.M("")
        .M(new string(
            ' ',
            1))
    .M(new string(
        ' ',
        1))
            .M(new string(
                ' ',
                1))|];
    }
}
""", """
class C
{
    C M(string s) 
    {
        var x = new C();

        return x.M("")
            .M(new string(
                ' ',
                1))
            .M(new string(
                ' ',
                1))
            .M(new string(
                ' ',
                1));
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_TopLevelStatement_SwitchStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
var s = "";

s = [|s.ToString().ToString()
.ToString()|];

switch (s)
{
    default:
        break;
}
""", """
var s = "";

s = s.ToString().ToString()
    .ToString();

switch (s)
{
    default:
        break;
}
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_TopLevelStatement_ForEachStatement()
    {
        await VerifyDiagnosticAndFixAsync("""
var s = "";

s = [|s.ToString().ToString()
.ToString()|];

foreach (char ch in s)
{
    var x = ch;
}
""", """
var s = "";

s = s.ToString().ToString()
    .ToString();

foreach (char ch in s)
{
    var x = ch;
}
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_TopLevelStatement()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

Console
    .WriteLine();

partial class Program
{
    void Main(string[] args)
    {
    }
}
", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_TopLevelStatement2()
    {
        await VerifyDiagnosticAndFixAsync("""
var s = "";

s = [|s.ToString().ToString()
.ToString()|];
""", """
var s = "";

s = s.ToString().ToString()
    .ToString();
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_TopLevelStatement3()
    {
        await VerifyDiagnosticAndFixAsync("""
var s = "";

s = [|s.ToString().ToString()

.ToString()|];
""", """
var s = "";

s = s.ToString().ToString()
    .ToString();
""", options: Options.WithCompilationOptions(Options.CompilationOptions.WithOutputKind(OutputKind.ConsoleApplication)));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    C M() 
    {
        var x = new C();

        return x.M().M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """.ToString();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_FourQuotes()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """"
            a
            b
            """".ToString();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_SameLineAsEquals()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s = """
            a
            b
            """.ToString();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_MultipleCalls()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """.ToString().Trim().ToString();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_ConditionalAccess()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """?.ToString()?.Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_ElementAccess()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """.Trim()[0].ToString();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_Utf8RawStringLiteral()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M()
    {
        var s =
            """
            a
            b
            """u8.ToArray();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_InterpolatedRawStringLiteral()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            $"""
            a
            {p}
            """.ToString().Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_VerbatimStringLiteral()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s = @"a
  b".ToString().Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_InterpolatedVerbatimStringLiteral()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s = $@"a
  {p}".ToString().Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task TestNoDiagnostic_RawStringLiteral_WrappedCorrectly()
    {
        await VerifyNoDiagnosticAsync("""""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """.ToString()
                .Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_RawStringLiteral_WrongIndentation()
    {
        await VerifyDiagnosticAndFixAsync("""""
class C
{
    void M(object p)
    {
        var s =
            [|"""
            a
            b
            """.ToString()
            .Trim()|];
    }
}
""""", """""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """.ToString()
                .Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_RawStringLiteral_WrapAndIndent()
    {
        await VerifyDiagnosticAndFixAsync("""""
class C
{
    void M(object p)
    {
        var s =
            [|"""
            a
            b
            """
                .ToString().Trim()|];
    }
}
""""", """""
class C
{
    void M(object p)
    {
        var s =
            """
            a
            b
            """
                .ToString()
                .Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_InterpolatedRawStringLiteral_WrongIndentation()
    {
        await VerifyDiagnosticAndFixAsync("""""
class C
{
    void M(object p)
    {
        var s =
            [|$"""
            a
            {p}
            """.ToString()
            .Trim()|];
    }
}
""""", """""
class C
{
    void M(object p)
    {
        var s =
            $"""
            a
            {p}
            """.ToString()
                .Trim();
    }
}
""""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FixFormattingOfCallChain)]
    public async Task Test_VerbatimStringLiteral_WrongIndentation()
    {
        await VerifyDiagnosticAndFixAsync("""""
class C
{
    void M(object p)
    {
        var s = [|@"a
  b".ToString()
        .Trim()|];
    }
}
""""", """""
class C
{
    void M(object p)
    {
        var s = @"a
  b".ToString()
            .Trim();
    }
}
""""");
    }
}
