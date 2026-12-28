// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1202AvoidNullReferenceExceptionTests2 : AbstractCSharpDiagnosticVerifier<AvoidNullReferenceExceptionAnalyzer, AvoidNullReferenceExceptionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.AvoidNullReferenceException;

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    [InlineData("(x as string)[|.|]ToString()", "(x as string)?.ToString()")]
    [InlineData("(x as string)[|[[|]0]", "(x as string)?[0]")]
    public async Task Test_AsExpression(string source, string expected)
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        object x = null;
        var y = [||];
    }
}
", source, expected);
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task Test_AwaitExpression()
    {
        await VerifyDiagnosticAsync(@"
using System.Threading.Tasks;

static class C
{
    public static async Task M(object x)
    {
        await (x as string)[|.|]M2().ConfigureAwait(true);
    }

    public static async Task M2(this string s) => await Task.CompletedTask;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoFix_AwaitExpression()
    {
        await VerifyDiagnosticAndNoFixAsync(@"
using System.Threading.Tasks;

static class C
{
    public static async Task M(object x)
    {
        await (x as string)[|.|]M2().ConfigureAwait(true);
    }

    public static async Task M2(this string s) => await Task.CompletedTask;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_UnconstrainedTypeParameter()
    {
        await VerifyNoDiagnosticAsync(@"
class C<T>
{
    T P { get; }

    void M()
    {
        object x = null;

        x = (x as C<T>).P;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_UnconstrainedTypeParameter2()
    {
        await VerifyNoDiagnosticAsync(@"
class C<T, U> where T : B<U>
{
    T P { get; }

    void M()
    {
        object x = null;

        x = (x as C<T, U>).P.M();
    }
}

class B<T>
{
    public T M() => default;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_ExtensionMethod()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M()
    {
        object x = null;

        (x as C).EM();
    }
}

static class E
{
    public static C EM(this C c) => c;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_ThisCastedToItsInterface()
    {
        await VerifyNoDiagnosticAsync(@"
interface I
{
    void M();
}

class C : I
{
    public void M() 
    {
        (this as I).M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_ExpressionIsDefinitelyNotNull()
    {
        await VerifyNoDiagnosticAsync(@"
#nullable enable

public interface I
{
    void M() { }
}

public class P : I;

public class C
{
    public required P P { get; set; }

    public void M()
    {
        if (this.P is not null)
        {
            (this.P as I).M();
        }
    }
}
");
    }

#if ROSLYN_5_0
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_ExtensionBlock_Method()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string).GetString();
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task TestNoDiagnostic_ExtensionBlock_Property()
    {
        await VerifyNoDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string).Value;
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task Test_ExtensionBlock_NormalMethod()
    {
        await VerifyDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string)[|.|]ToUpper();
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task Test_ExtensionBlock_NormalProperty()
    {
        await VerifyDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string)[|.|]Length;
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task Test_ExtensionBlock_MethodChain()
    {
        await VerifyDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string)[|.|]GetString().Length;
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AvoidNullReferenceException)]
    public async Task Test_ExtensionBlock_PropertyChain()
    {
        await VerifyDiagnosticAsync("""
class C
{
    void M(object x)
    {
        var y = (x as string)[|.|]Value.Length;
    }
}

static class E
{
    extension(string s)
    {
        public string GetString() => s ?? "";

        public string Value => s ?? "";
    }
}
""");
    }
#endif
}
