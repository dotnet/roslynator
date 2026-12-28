// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.Analysis.UnusedMember;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1213RemoveUnusedMemberDeclarationTests : AbstractCSharpDiagnosticVerifier<UnusedMemberAnalyzer, UnusedMemberCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.RemoveUnusedMemberDeclaration;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Method()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private string [|M|]() => null;
}
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Property()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private string [|P|] { get; }
}
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Method_Recursive()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    void [|M|]()
    {
        M();
    }
}
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Method_IfElsePreprocessorDirectives()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    private void [|M|]()
    {
#if DEBUG
#else
#endif
    }
}
", @"
class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Method_PragmaPreprocessorDirectives()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
        private void [|M|]()
        {
        }

#pragma warning disable IDE0001
        private const int [|K|] = 0;
}
", @"
class C
{
#pragma warning disable IDE0001
        }
");
    }

#if ROSLYN_TEST_4_14_OR_GREATER
    // Expected trivia formatting matches the newer Roslyn formatter.
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_Method_RegionPreprocessorDirectives()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    #region R
    private void [|M|]()
    {
    #endregion R
    }
}
", @"
class C
{
    #region R
    
    #endregion R
}
");
    }

#endif

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_Property_AttributeArgument_NameOf()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

class C
{
    private string P { get; }

    [Foo(nameof(P))]
    public string P2 { get; }
}

class FooAttribute : Attribute
{
    public FooAttribute(string s)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_Method_AttributeArgument_NameOf()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

class C
{
    private string M() => null;

    [Foo(nameof(M))]
    public string M2() => null;
}

class FooAttribute : Attribute
{
    public FooAttribute(string s)
    {
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_Method_Argument_NameOf()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    string M() => null;

    public string M2(string s = nameof(M)) => s;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_Indexer_Argument_NameOf()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    string M { get; }

    string this[int index, string s = nameof(M)] => s;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_ExtensionMethod()
    {
        await VerifyNoDiagnosticAsync(@"
static class C
{
    public static bool M(this string s)
    {
        return s.M2();
    }

    private static bool M2(this string s)
    {
        return s == null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_DelegateAsReturnType()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    private delegate void D(object p);

    private D M()
    {
        return default;
    }

    public void M2() => M();
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_UnbalancedPreprocessorDirectives()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
#if DEBUG
    void M()
#else
    void M()
#endif
    {
        M();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_LateBound()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    void M()
    {
        dynamic x = 1;
        Foo(x);

        x = 1.1;
        Foo(x);
    }

    void Foo(int _) => M();

    void Foo(double _) => M();
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_StructLayoutAttribute()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct S
{
    private int F;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_DelegateAsTypeArgument()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;

class C
{
    private delegate string D(int value);

    public void M()
    {
        var x = new Dictionary<string, D>();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_OverloadResolutionFailure()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

class C
{
    readonly CustomTimer customtimer = new CustomTimer();

    C()
    {
        customtimer.Tick += CustomTimer_Tick;
    }

    void CustomTimer_Tick(object _, EventArgs __)
    {
    }
}
", options: Options.AddAllowedCompilerDiagnosticId("CS0246"));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_Stackalloc()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

class C
{
    private const int K = 64;

    public void M()
    {
        Span<char> buffer = stackalloc char[K];
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_UnityScriptMethods()
    {
        await VerifyNoDiagnosticAsync(@"
using UnityEngine;

class C : MonoBehaviour
{
    private void Awake()
    {
    }
}

namespace UnityEngine
{
    class MonoBehaviour
    {
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.UnityCodeAnalysisEnabled, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_UnityScriptMethods_Start()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections;
using UnityEngine;

class C : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield break;
    }
}

namespace UnityEngine
{
    class MonoBehaviour
    {
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.UnityCodeAnalysisEnabled, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_PrimaryConstructor()
    {
        await VerifyNoDiagnosticAsync("""
using System;

class Class([My(Class.Const)] int i)
{
    private const string Const = "const";
}

class MyAttribute : Attribute
{
    public MyAttribute(string s)
    {
    }
}
""", options: Options.AddAllowedCompilerDiagnosticId("CS9113"));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_BaseList()
    {
        await VerifyNoDiagnosticAsync(@"
using System;

internal abstract class B(Action action)
{
    public Action Action { get; } = action;
}

internal sealed class C() : B(Do)
{
    private static void Do()
    {
    }
}");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_InlineArray()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Runtime.CompilerServices;

[InlineArray(InlineCapacity)]
internal struct InlineBuffer
{
    internal const int InlineCapacity = 31;
    private byte _element0;
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_InlineArrayStaticField()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Runtime.CompilerServices;

[InlineArray(4)]
internal struct InlineBuffer
{
    private byte _element0;
    private static int [|_unused|];
}
", @"
using System.Runtime.CompilerServices;

[InlineArray(4)]
internal struct InlineBuffer
{
    private byte _element0;
}
");
    }

#if ROSLYN_5_0
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_ExtensionBlock_Method()
    {
        await VerifyDiagnosticAndFixAsync("""
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;

        private int [|P|]() => s.Length;
    }
}
""", """
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_ExtensionBlock_Property()
    {
        await VerifyDiagnosticAndFixAsync("""
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;

        private int [|P|] => s.Length;
    }
}
""", """
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_ExtensionBlock_RecursiveMethod()
    {
        await VerifyDiagnosticAndFixAsync("""
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;

        private int [|P|](bool f) => (f) ? s.P(false) : E.P(s, true);
    }
}
""", """
public static class E
{
    extension(string s)
    {
        public int M() => s.Length;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_ExtensionBlock()
    {
        await VerifyNoDiagnosticAsync("""
using System;
using System.Collections.Generic;

public static class E
{
    extension(string s)
    {
        private int Instance() => s.Length;

        private int Property => s.Length;

        private static int Static() => 0;

        private int Implementation() => s.Length;

        private int ImplementationWithoutType() => s.Length;

        private int MethodGroup() => s.Length;

        private int Generic<T>(T value) => s.Length;

        public int M() => s.Instance() + s.Property + string.Static();
    }

    extension<T>(IEnumerable<T> items)
    {
        private int GenericBlock() => 0;

        private int GenericBlockProperty => 0;

        private int GenericBlockImplementation() => 0;
    }

    public static int M2(string s) => E.Implementation(s) + ImplementationWithoutType(s) + s.Generic<int>(1);

    public static Func<string, int> M3() => E.MethodGroup;

    public static int M4(List<int> x) => x.GenericBlock() + x.GenericBlockProperty + E.GenericBlockImplementation(x);
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_MemberUsedInExtensionBlock()
    {
        await VerifyNoDiagnosticAsync("""
using System.Collections.Generic;

public static class E
{
    private const int C = 1;

    private static int M(string s) => s.Length;

    extension<T>(IEnumerable<T> items) where T : class
    {
        public int M2(string s) => M(s) + C;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task Test_ExtensionBlock_NameOf_ContainingClassIsReceiver()
    {
        await VerifyDiagnosticAsync("""
public static class E
{
    extension(object)
    {
        private static int P(int x) => x;

        private static int [|Unused|]() => 1;
    }

    public static string M() => nameof(E.P);
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.RemoveUnusedMemberDeclaration)]
    public async Task TestNoDiagnostic_ExtensionBlock_NameOf()
    {
        await VerifyNoDiagnosticAsync("""
public static class E
{
    extension(string s)
    {
        private int P() => s.Length;
    }

    public static string M() => nameof(E.P);
}
""");
    }
#endif
}
