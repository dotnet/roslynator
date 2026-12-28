// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.Analysis.MakeMemberReadOnly;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1169MakeFieldReadOnlyTests : AbstractCSharpDiagnosticVerifier<MakeMemberReadOnlyAnalyzer, MemberDeclarationCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.MakeFieldReadOnly;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_InstanceField()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    [|private string _f1;|]
    [|private string _f2;|]

    public C()
    {
        _f1 = null;
    }
}
", @"
class C
{
    private readonly string _f1;
    private readonly string _f2;

    public C()
    {
        _f1 = null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_InstanceField_Int32()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    [|private int _f;|]

    public C()
    {
        _f = 0;
    }
}
", @"
class C
{
    private readonly int _f;

    public C()
    {
        _f = 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_InstanceField_Enum()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System;

class C
{
    [|private StringSplitOptions _f;|]

    public C()
    {
        _f = 0;
    }
}
", @"
using System;

class C
{
    private readonly StringSplitOptions _f;

    public C()
    {
        _f = 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_InstanceField_ReadOnlyStruct()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    [|private B _f;|]

    public C()
    {
        _f = default;
    }
}

readonly struct B
{
}
", @"
class C
{
    private readonly B _f;

    public C()
    {
        _f = default;
    }
}

readonly struct B
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_StaticField()
    {
        await VerifyDiagnosticAndFixAsync(@"
class C
{
    [|private static string _f;|]

    static C()
    {
        _f = null;
    }
}
", @"
class C
{
    private static readonly string _f;

    static C()
    {
        _f = null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_Assigned()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    int _f;

    void M()
    {
        _f = 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_Struct()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    B _f;
}

struct B
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_Tuple()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    private int _tuple1;
    private int _tuple2;

    void M()
    {
        (_tuple1, _tuple2) = default((int, int));
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_AssignedInConstructor_LocalFunction()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    int _f;

    public C()
    {
        void LF()
        {
            _f = 0;
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_AssignedInConstructor_SimpleLambda()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using System.Collections.Generic;

class C
{
    private string _f;

    public C()
    {
        var items = new List<string>();

        IEnumerable<string> q = items.Select(f =>
        {
            _f = null;
            return f;
        });
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_AssignedInConstructor_ParenthesizedLambda()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using System.Collections.Generic;

class C
{
    private string _f;

    public C()
    {
        var items = new List<string>();

        IEnumerable<string> q = items.Select((f) =>
        {
            _f = null;
            return f;
        });
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_AssignedInConstructor_AnonymousMethod()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using System.Collections.Generic;

class C
{
    private string _f;

    public C()
    {
        var items = new List<string>();

        IEnumerable<string> q = items.Select(delegate (string f)
        {
            _f = null;
            return f;
        });
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_StaticFieldAssignedInInstanceConstructor()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    static int _f;

    public C()
    {
        _f = 0;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_Generic()
    {
        await VerifyNoDiagnosticAsync(@"
class B
{
}

class C<T> : B
{
    B _f;

    C<TResult> M<TResult>()
    {
        return new C<TResult>() { _f = this };
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_ReturnRef()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    int _f;

    ref int M()
    {
        return ref _f;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_SuppressNullableWarning()
    {
        await VerifyNoDiagnosticAsync(@"
class C
{
    int _a;

    void M(ref int x) {}
    void M2() {M(ref _a!);} 
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_RefInRef()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Runtime.CompilerServices;
class C
{
    int _a;
    ref int M2() {return ref Unsafe.Add(ref _a, 3);} 
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_UnitySerializeAttribute()
    {
        await VerifyNoDiagnosticAsync(@"
using System;
using UnityEngine;

class C
{
    [SerializeField]
    private string f;
}

namespace UnityEngine
{
    class SerializeField : Attribute
    {
    }
}
", options: Options.AddConfigOption(ConfigOptionKeys.UnityCodeAnalysisEnabled, true));
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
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

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    [InlineData("_f.Inc()")]
    [InlineData("this._f.Inc()")]
    [InlineData("(_f).Inc()")]
    [InlineData("other._f.Inc()")]
    [InlineData("other?._f.Inc()")]
    public async Task TestNoDiagnostic_RefExtensionMethodReceiver(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
static class E
{
    public static void Inc(this ref int value) { value++; }
}

class C
{
    private int _f = 1;

    int M(C other)
    {
        {{expression}};
        return _f;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_RefExtensionMethodReceiver_StaticField()
    {
        await VerifyNoDiagnosticAsync("""
static class E
{
    public static void Inc(this ref int value) { value++; }
}

class C
{
    private static int _f = 1;

    void M()
    {
        C._f.Inc();
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_RefExtensionMethodReceiver_LambdaInConstructor()
    {
        await VerifyNoDiagnosticAsync("""
using System;

static class E
{
    public static void Inc(this ref int value) { value++; }
}

class C
{
    private int _f = 1;

    public C()
    {
        Action a = () => _f.Inc();
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task Test_RefExtensionMethodReceiver_Constructor()
    {
        await VerifyDiagnosticAndFixAsync("""
static class E
{
    public static void Inc(this ref int value) { value++; }
}

class C
{
    [|private int _f = 1;|]

    public C()
    {
        _f.Inc();
        this._f.Inc();
    }
}
""", """
static class E
{
    public static void Inc(this ref int value) { value++; }
}

class C
{
    private readonly int _f = 1;

    public C()
    {
        _f.Inc();
        this._f.Inc();
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    [InlineData("this int")]
    [InlineData("this in int")]
    public async Task Test_ExtensionMethodReceiver_NotRef(string parameter)
    {
        await VerifyDiagnosticAndFixAsync($$"""
static class E
{
    public static int Get({{parameter}} value) => value;
}

class C
{
    [|private int _f = 1;|]

    int M() => _f.Get() + this._f.Get();
}
""", $$"""
static class E
{
    public static int Get({{parameter}} value) => value;
}

class C
{
    private readonly int _f = 1;

    int M() => _f.Get() + this._f.Get();
}
""");
    }

#if ROSLYN_5_0
    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    [InlineData("_f.Inc()")]
    [InlineData("this._f.Inc()")]
    [InlineData("_f.IncP")]
    [InlineData("this._f.IncP")]
    [InlineData("_f.Generic()")]
    public async Task TestNoDiagnostic_RefExtensionBlockReceiver(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
static class E
{
    extension(ref int value)
    {
        public int Inc() { value++; return value; }

        public int IncP { get { value++; return value; } }
    }

    extension<T>(ref T value) where T : struct
    {
        public T Generic() { value = default; return value; }
    }
}

class C
{
    private int _f = 1;

    int M()
    {
        return {{expression}};
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    public async Task TestNoDiagnostic_RefExtensionBlockReceiver_PropertySetter()
    {
        await VerifyNoDiagnosticAsync("""
static class E
{
    extension(ref int i)
    {
        public int P { get => i; set { i = value; } }
    }
}

class C
{
    private int _f = 1;

    void M()
    {
        _f.P = 1;
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    [InlineData("int")]
    [InlineData("in int")]
    public async Task Test_ExtensionBlockReceiver_NotRef(string parameter)
    {
        await VerifyDiagnosticAndFixAsync($$"""
static class E
{
    extension({{parameter}} value)
    {
        public int Get() => value;

        public int P => value;
    }
}

class C
{
    [|private int _f = 1;|]

    int M() => _f.Get() + this._f.P;
}
""", $$"""
static class E
{
    extension({{parameter}} value)
    {
        public int Get() => value;

        public int P => value;
    }
}

class C
{
    private readonly int _f = 1;

    int M() => _f.Get() + this._f.P;
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.MakeFieldReadOnly)]
    [InlineData("other?._f = 2")]
    [InlineData("other?._f += 2")]
    public async Task TestNoDiagnostic_NullConditionalAssignment(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
class C
{
    private int _f = 1;

    public C()
    {
    }

    public C(C other)
    {
        {{expression}};
    }

    int M() => _f;
}
""");
    }
#endif
}
