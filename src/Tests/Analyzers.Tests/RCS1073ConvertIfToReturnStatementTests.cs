// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1073ConvertIfToReturnStatementTests : AbstractCSharpDiagnosticVerifier<IfStatementAnalyzer, IfStatementCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.ConvertIfToReturnStatement;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task Test_IfElse()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        //x
        [|if (x)
        {
            return true;
        }
        else
        {
            return false;
        }|]
    }
}
", @"
class C
{
    bool M()
    {
        bool x = false;
        //x
        return x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task Test_IfReturn()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        //x
        [|if (x)
        {
            return true;
        }|]

        return false;
    }
}
", @"
class C
{
    bool M()
    {
        bool x = false;
        //x
        return x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task Test_IfReturn_EqualsToNull()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    string M()
    {
        string x = null;

        [|if (x == null)
        {
            return null;
        }
        else
        {
            return x;
        }|]
    }
}
", @"
class C
{
    string M()
    {
        string x = null;

        return x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task Test_IfReturn_IsNull()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    string M()
    {
        string x = null;

        [|if (x is null)
        {
            return null;
        }
        else
        {
            return x;
        }|]
    }
}
", @"
class C
{
    string M()
    {
        string x = null;

        return x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task TestNoDiagnostic_IfElseContainsComment()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        if (x)
        {
            return true;
        }
        else
        {
            //x
            return false;
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task TestNoDiagnostic_IfElseContainsDirective()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        if (x)
        {
            return true;
        }
        else
        {
#if DEBUG
            return false;
#endif
        }
    }
}
", options: Options.WithDebugPreprocessorSymbol());
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task TestNoDiagnostic_IfReturnContainsComment()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        if (x)
        {
            return true;
        }

        //x
        return false;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task TestNoDiagnostic_IfReturnContainsDirective()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    bool M()
    {
        bool x = false;
        if (x)
        {
            return true;
        }

#if DEBUG
        return false;
#endif
    }
}
", options: Options.WithDebugPreprocessorSymbol());
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task Test_FloatingPointComparison()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    bool M(double x)
    {
        [|if (x > 1)
        {
            return false;
        }
        else
        {
            return true;
        }|]
    }
}
", @"
class C
{
    bool M(double x)
    {
        return !(x > 1);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ConvertIfToReturnStatement)]
    public async Task TestNoDiagnostic_OverloadedNullComparison()
    {
        await VerifyNoDiagnosticAsync(@"
#pragma warning disable CS0660, CS0661

class C
{
    C M(C x)
    {
        if (x != null)
        {
            return x;
        }
        else
        {
            return null;
        }
    }

    public static bool operator ==(C left, C right) => false;
    public static bool operator !=(C left, C right) => true;
}
");
    }
}
