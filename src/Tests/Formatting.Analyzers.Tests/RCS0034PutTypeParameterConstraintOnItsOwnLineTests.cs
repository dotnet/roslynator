// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.Formatting.CodeFixes.CSharp;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.Formatting.CSharp.Tests;

public class RCS0034PutTypeParameterConstraintOnItsOwnLineTests : AbstractCSharpDiagnosticVerifier<PutTypeParameterConstraintOnItsOwnLineAnalyzer, TypeParameterConstraintClauseSyntaxCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.PutTypeParameterConstraintOnItsOwnLine;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_Class()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    class C<T1, T2>[| |]where T1 : struct[| |]where T2 : struct
    {
    }
}
", @"
namespace N
{
    class C<T1, T2>
        where T1 : struct
        where T2 : struct
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_Struct()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    struct S<T1, T2>[| |]where T1 : struct[| |]where T2 : struct
    {
    }
}
", @"
namespace N
{
    struct S<T1, T2>
        where T1 : struct
        where T2 : struct
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_Interface()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    interface I<T1, T2>[| |]where T1 : struct[| |]where T2 : struct
    {
    }
}
", @"
namespace N
{
    interface I<T1, T2>
        where T1 : struct
        where T2 : struct
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_Delegate()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    delegate void DelegateName<T1, T2>()[| |]where T1 : struct[| |]where T2 : struct;
}
", @"
namespace N
{
    delegate void DelegateName<T1, T2>()
        where T1 : struct
        where T2 : struct;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_Method()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    class C
    {
        void M<T1, T2>()[| |]where T1 : struct[| |]where T2 : struct
        {
        }
    }
}
", @"
namespace N
{
    class C
    {
        void M<T1, T2>()
            where T1 : struct
            where T2 : struct
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_LocalFunction()
    {
        await VerifyDiagnosticAndFixAsync(@"
namespace N
{
    class C
    {
        void M()
        {
            void M<T1, T2>()[| |]where T1 : struct[| |]where T2 : struct
            {
            }
        }
    }
}
", @"
namespace N
{
    class C
    {
        void M()
        {
            void M<T1, T2>()
                where T1 : struct
                where T2 : struct
            {
            }
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task TestNoDiagnostic_SingleConstraint()
    {
        await VerifyNoDiagnosticAsync(@"
class C<T> where T : struct
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task TestNoDiagnostic_PrimaryConstructor()
    {
        await VerifyNoDiagnosticAsync(@"
internal sealed class Example<TEntry, TValue>(TEntry entry)
    where TEntry : class
    where TValue : class
{
    public required TEntry Entry { get; set; } = entry;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task TestNoDiagnostic_PrimaryConstructor_MixedConstraints()
    {
        await VerifyNoDiagnosticAsync(@"
public class MixedConstraintService<TKey, TValue>(TKey key, TValue value)
    where TKey : notnull
    where TValue : new()
{
    public TKey Key { get; } = key;
    public TValue Value { get; } = value;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task TestNoDiagnostic_BaseType()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

public interface IBaseInterface<TType, TKey>
    where TType : class
    where TKey : struct, IEquatable<TKey>
{
}

public interface IInterface<TType, TKey> : IBaseInterface<TType, TKey>
    where TType : class
    where TKey : struct, IEquatable<TKey>
{
}");
    }

#if ROSLYN_5_0
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task Test_ExtensionBlock()
    {
        await VerifyDiagnosticAndFixAsync(@"
static class E
{
    extension<T1, T2>((T1, T2) x)[| |]where T1 : struct[| |]where T2 : struct
    {
    }
}
", @"
static class E
{
    extension<T1, T2>((T1, T2) x)
        where T1 : struct
        where T2 : struct
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.PutTypeParameterConstraintOnItsOwnLine)]
    public async Task TestNoDiagnostic_ExtensionBlock_SingleConstraint()
    {
        await VerifyNoDiagnosticAsync(@"
static class E
{
    extension<T>(T x) where T : struct
    {
    }
}
");
    }
#endif
}
