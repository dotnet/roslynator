// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1231MakeParameterRefReadOnlyTests : AbstractCSharpDiagnosticVerifier<RefReadOnlyParameterAnalyzer, ParameterCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.MakeParameterRefReadOnly;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Collections.Generic;

readonly struct C
{
    void M(C [|c|])
    {
        IEnumerable<object> LF()
        {
            yield return null;
        }
    }
}
", @"
using System.Collections.Generic;

readonly struct C
{
    void M(in C c)
    {
        IEnumerable<object> LF()
        {
            yield return null;
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_Assigned()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct C
{
    void M(C c)
    {
        c = default(C);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_ReferencedInLocalFunction()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct C
{
    void M(C c)
    {
        void LF()
        {
            var x = c;
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_ReferencedInLambda()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;

readonly struct C
{
    void M(C c)
    {
        var items = Enumerable.Empty<C>().Select(f => c);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_Iterator()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;

readonly struct C
{
    IEnumerable<object> M(C c)
    {
        yield return null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_DuplicateParameterName()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;

readonly struct C
{
    void M(C c, C c)
    {
    }
}
", options: Options.AddAllowedCompilerDiagnosticId("CS0100"));
    }

#if ROSLYN_TEST_4_12_OR_GREATER
    // Test source uses 'params ReadOnlySpan<T>' (params collections, C# 13 / Roslyn 4.12).
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_ParamsReadOnlySpan()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

readonly struct C
{
    void M(params ReadOnlySpan<C> c)
    {
    }
}
");
    }

#endif

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_MethodReferencedAsMethodGroup()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly struct B
    {
        public int P { get; }
    }

    bool M(B p) => p.P > 0;

    bool M(List<B> p) => p.Any(M);
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_LocalFunctionReferencedAsMethodGroup()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    readonly struct B
    {
        public int P { get; }
    }

    bool M(List<B> p)
    {
        return p.Any(M);

        bool M(B p2) => p2.P > 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_BoolType()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M(bool value)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_RefStruct_Returned()
    {
        await VerifyNoDiagnosticAsync(@"
public readonly ref struct RefStruct;

public static class Methods
{
    public static RefStruct DoSomething(RefStruct @struct)
    {
        return @struct;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_ExpressionTree()
    {
        await VerifyNoDiagnosticAsync(@"
using System;
using System.Linq;

class C
{
    public void M(DateTime dt)
    {
        var items = default(IQueryable<C>);

        var x = from item in items
            where item.P <= dt
            select item;
    }

    public DateTime P { get; set; }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_CancellationToken_SyncTaskReturningMethod()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Threading;
using System.Threading.Tasks;

class C
{
    public Task DoThatWay(CancellationToken cancellationToken)
    {
        return Task.FromCanceled(cancellationToken);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task Test_ReadOnlyStruct_SyncTaskReturningMethod()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Threading.Tasks;

readonly struct C
{
    public Task<int> M(C [|c|])
    {
        return Task.FromResult(c.GetHashCode());
    }
}
", @"
using System.Threading.Tasks;

readonly struct C
{
    public Task<int> M(in C c)
    {
        return Task.FromResult(c.GetHashCode());
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedConditionally()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            p = default;
        }

        return p.A;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedInLoop()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, int count)
    {
        for (int i = 0; i < count; i++)
        {
            p = default;
        }

        return p.A;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedConditionally_CompoundAssignment()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;

    public static S operator +(in S left, long right) => left;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            p += 1;
        }

        return p.A;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedConditionally_Increment()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;

    public static S operator ++(in S value) => value;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            p++;
        }

        return p.A;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedConditionally_Deconstruction()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b)
    {
        long x = 0;

        if (b)
        {
            (p, x) = (default(S), 1);
        }

        return p.A + x;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_PassedConditionallyByRef()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            M2(ref p);
        }

        return p.A;
    }

    void M2(ref S p)
    {
        p = default;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_PassedConditionallyByOut()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            M2(out p);
        }

        return p.A;
    }

    void M2(out S p)
    {
        p = default;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_RefLocal()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b)
    {
        if (b)
        {
            ref S x = ref p;
            x = default;
        }

        return p.A;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task TestNoDiagnostic_AssignedConditionally_ExpressionBody()
    {
        await VerifyNoDiagnosticAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S p, bool b) => (b) ? (p = default).A : p.A;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task Test_OtherParameterIsAssigned()
    {
        await VerifyDiagnosticAndFixAsync(@"
readonly struct S
{
    public readonly long A;

    public long GetValue() => A;
}

class C
{
    long M(S p, S [|q|], bool b)
    {
        if (b)
        {
            p = q;
        }

        while (q.GetValue() > 0)
        {
            M2(q);
        }

        return p.A + q.A + q.GetHashCode();
    }

    void M2(in S p)
    {
    }
}
", @"
readonly struct S
{
    public readonly long A;

    public long GetValue() => A;
}

class C
{
    long M(S p, in S q, bool b)
    {
        if (b)
        {
            p = q;
        }

        while (q.GetValue() > 0)
        {
            M2(q);
        }

        return p.A + q.A + q.GetHashCode();
    }

    void M2(in S p)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeParameterRefReadOnly)]
    public async Task Test_ExpressionBody()
    {
        await VerifyDiagnosticAndFixAsync(@"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(S [|p|], bool b) => (b) ? p.A : 0;
}
", @"
readonly struct S
{
    public readonly long A;
}

class C
{
    long M(in S p, bool b) => (b) ? p.A : 0;
}
");
    }
}
