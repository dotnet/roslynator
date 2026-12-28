// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.Formatting.CodeFixes.CSharp;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

public class RCS0023FormatTypeDeclarationBracesTests : AbstractCSharpDiagnosticVerifier<FormatTypeDeclarationBracesAnalyzer, MemberDeclarationCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.FormatTypeDeclarationBraces;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
[|{|]}
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task Test_WithWhitespace()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
[|{|] }
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task TestNoDiagnostic_EmptyLine()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{

}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task TestNoDiagnostic_NoBraces()
    {
        await VerifyNoDiagnosticAsync(@"
class C;
");
    }

#if ROSLYN_5_0
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task Test_ExtensionBlock()
    {
        await VerifyDiagnosticAndFixAsync(@"
static class E
{
    extension(string s)
    [|{|] }
}
", @"
static class E
{
    extension(string s)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.FormatTypeDeclarationBraces)]
    public async Task TestNoDiagnostic_ExtensionBlock()
    {
        await VerifyNoDiagnosticAsync(@"
static class E
{
    extension(string s)
    {
        public int P => 1;
    }
}
");
    }
#endif
}
