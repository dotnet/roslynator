// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1139AddSummaryElementToDocumentationCommentTests : AbstractCSharpDiagnosticVerifier<SingleLineDocumentationCommentTriviaAnalyzer, DocumentationCommentCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.AddSummaryElementToDocumentationComment;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task Test_Class()
    {
        await VerifyDiagnosticAndFixAsync("""
///[| <typeparam name="T"></typeparam>
|]class C<T>
{
}
""", """
/// <summary>
/// 
/// </summary>
/// <typeparam name="T"></typeparam>
class C<T>
{
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialClassWithContentElement()
    {
        await VerifyNoDiagnosticAsync(@"
/// <summary>
/// x
/// </summary>
partial class C
{
}

/// <content>
/// x
/// </content>
partial class C
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_ExtensionBlock_WithoutSummary()
    {
        await VerifyNoDiagnosticAsync("""
static class C
{
    /// <param name="x">x</param>
    /// <typeparam name="T">T</typeparam>
    extension<T>(T x) where T : struct
    {
        public int M() => 0;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialClass_SummaryInOtherDocument()
    {
        await VerifyNoDiagnosticAsync("""
/// <remarks>x</remarks>
partial class C
{
}
""", additionalFiles: new[]
        {
            """
partial class C
{
}
""",
            """
/// <summary>x</summary>
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialClass_WithAttribute()
    {
        await VerifyNoDiagnosticAsync("""
/// <remarks>x</remarks>
[System.Obsolete]
partial class C
{
}
""", additionalFiles: new[]
        {
            """
/// <summary>x</summary>
[System.Serializable]
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialClass_InheritDocInOtherDocument()
    {
        await VerifyNoDiagnosticAsync("""
/// <remarks>x</remarks>
partial class C
{
}
""", additionalFiles: new[]
        {
            """
/// <inheritdoc/>
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialClass_IncludeInOtherDocument()
    {
        await VerifyNoDiagnosticAsync("""
/// <remarks>x</remarks>
partial class C
{
}
""", additionalFiles: new[]
        {
            """
/// <include file='x.xml' path='x'/>
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestDiagnostic_PartialClass_NoSummaryInAnyPart()
    {
        await VerifyDiagnosticAsync("""
///[| <remarks>x</remarks>
|]partial class C
{
}
""", additionalFiles: new[]
        {
            """
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestDiagnostic_PartialClass_ContentInOtherDocument()
    {
        await VerifyDiagnosticAsync("""
///[| <remarks>x</remarks>
|]partial class C
{
}
""", additionalFiles: new[]
        {
            """
/// <content>x</content>
partial class C
{
}
""",
        });
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialMethod_SummaryOnImplementation()
    {
        await VerifyNoDiagnosticAsync("""
partial class C
{
    /// <remarks>x</remarks>
    public partial void M();

    /// <summary>x</summary>
    public partial void M() { }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestDiagnostic_PartialMethod_SummaryOnDefinition()
    {
        await VerifyDiagnosticAsync("""
partial class C
{
    /// <summary>x</summary>
    public partial void M();

    ///[| <remarks>x</remarks>
|]    public partial void M() { }
}
""");
    }

#if ROSLYN_TEST_4_12_OR_GREATER
    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    public async Task TestNoDiagnostic_PartialProperty_SummaryOnImplementation()
    {
        await VerifyNoDiagnosticAsync("""
partial class C
{
    /// <remarks>x</remarks>
    public partial int P { get; }

    /// <summary>x</summary>
    public partial int P => 0;
}
""");
    }
#endif

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.AddSummaryElementToDocumentationComment)]
    [InlineData("class")]
    [InlineData("struct")]
    [InlineData("record")]
    [InlineData("record struct")]
    public async Task Test_PrimaryConstructor(string keyword)
    {
        await VerifyDiagnosticAsync($$"""
///[| <param name="a">x</param>
|]{{keyword}} C(int a)
{
    public int B { get; } = a;
}
""", options: Options.AddAllowedCompilerDiagnosticId("CS0518"));
    }
}
