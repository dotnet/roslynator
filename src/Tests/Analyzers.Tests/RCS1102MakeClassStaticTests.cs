// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1102MakeClassStaticTests : AbstractCSharpDiagnosticVerifier<MakeClassStaticAnalyzer, ClassDeclarationCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.MakeClassStatic;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync(@"
class [|C|]
{
    static void M()
    {
    }
}
", @"
static class C
{
    static void M()
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task Test2()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System;

public class [|C|]
{
    public const string K = null;

    private static readonly string _f;

    public static string P { get; set; }

    public static event EventHandler E;

    public static void M()
    {
    }

    public class C2
    {
    }

    public struct ST
    {
    }

    public interface I
    {
    }

    public delegate void D();

    public enum EM
    {
    }
}
", @"
using System;

public static class C
{
    public const string K = null;

    private static readonly string _f;

    public static string P { get; set; }

    public static event EventHandler E;

    public static void M()
    {
    }

    public class C2
    {
    }

    public struct ST
    {
    }

    public interface I
    {
    }

    public delegate void D();

    public enum EM
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_SealedClass()
    {
        await VerifyNoDiagnosticAsync(@"
sealed class C
{
    const string K = null;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_ImplementsInterface()
    {
        await VerifyNoDiagnosticAsync(@"
class C : I
{
    const string K = null;
}

interface I
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_TypeArgument()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;

class C
{
    static void M()
    {
        var x = new List<C>();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_ReturnType()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    static C M()
    {
        return null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_NestedClass()
    {
        await VerifyNoDiagnosticAsync(@"
public class Class1<T>
{
    public sealed class Class2 : Class1<T>
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_OnlyNestedTypes_UsedAsTypeArgument()
    {
        await VerifyNoDiagnosticAsync(@"
public class Create<TEntity, TDto> where TEntity : Common
{
    public class Command
    {
        public TDto Value { get; set; }
    }

    public class Handler
    {
        public void Handle(Command command)
        {
        }
    }
}

public class Common
{
}

public class Foo : Common
{
}

public class Bar
{
}

public static class Registration
{
    public static void Register<T>()
    {
    }

    public static void M()
    {
        Register<Create<Foo, Bar>>();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_OnlyNestedTypes_Struct()
    {
        await VerifyNoDiagnosticAsync(@"
public class C
{
    public struct S
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task TestNoDiagnostic_OnlyNestedTypes_StaticAndNonStaticClass()
    {
        await VerifyNoDiagnosticAsync(@"
public class C
{
    public static class C2
    {
        public const string K = null;
    }

    public class C3
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task Test_OnlyNestedTypes_StaticClass()
    {
        await VerifyDiagnosticAndFixAsync(@"
public class [|C|]
{
    public static class C2
    {
        public const string K = null;
    }
}
", @"
public static class C
{
    public static class C2
    {
        public const string K = null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task Test_OnlyNestedTypes_InterfaceDelegateEnum()
    {
        await VerifyDiagnosticAndFixAsync(@"
public class [|C|]
{
    public interface I
    {
    }

    public delegate void D();

    public enum EM
    {
    }
}
", @"
public static class C
{
    public interface I
    {
    }

    public delegate void D();

    public enum EM
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeClassStatic)]
    public async Task Test_StaticMemberAndNestedClassWithInstanceMembers()
    {
        await VerifyDiagnosticAndFixAsync(@"
public class [|C|]
{
    public static void M()
    {
    }

    public class C2
    {
        public int P { get; set; }
    }
}
", @"
public static class C
{
    public static void M()
    {
    }

    public class C2
    {
        public int P { get; set; }
    }
}
");
    }
}
