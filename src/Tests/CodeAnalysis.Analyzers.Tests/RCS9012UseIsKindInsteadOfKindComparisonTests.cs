// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CodeAnalysis.CSharp.Tests;

public class RCS9012UseIsKindInsteadOfKindComparisonTests : AbstractCSharpDiagnosticVerifier<UseIsKindInsteadOfKindComparisonAnalyzer, UseIsKindInsteadOfKindComparisonCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = CodeAnalysisDiagnosticRules.UseIsKindInsteadOfKindComparison;

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_Equals()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if ([|node.Kind() == SyntaxKind.IdentifierName|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_NotEquals()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if ([|node.Kind() != SyntaxKind.IdentifierName|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (!node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_Equals_KindOnRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if ([|SyntaxKind.IdentifierName == node.Kind()|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_ConditionalAccess()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if ([|node?.Kind() == SyntaxKind.IdentifierName|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_LogicalOr()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if ([|node.Kind() == SyntaxKind.IfStatement|] || [|node.Kind() == SyntaxKind.WhileStatement|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (node.IsKind(SyntaxKind.IfStatement) || node.IsKind(SyntaxKind.WhileStatement)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_IsKind()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node = null;

        if (node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_KindComparedToKind()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node1 = null;
        SyntaxNode node2 = null;

        if (node1.Kind() == node2.Kind()) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_LogicalOr_DifferentReceivers()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node1 = null;
        SyntaxNode node2 = null;

        if ([|node1.Kind() == SyntaxKind.IfStatement|] || [|node2.Kind() == SyntaxKind.WhileStatement|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxNode node1 = null;
        SyntaxNode node2 = null;

        if (node1.IsKind(SyntaxKind.IfStatement) || node2.IsKind(SyntaxKind.WhileStatement)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SyntaxToken()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxToken token = default;

        if ([|token.Kind() == SyntaxKind.SemicolonToken|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxToken token = default;

        if (token.IsKind(SyntaxKind.SemicolonToken)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SyntaxTrivia()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxTrivia trivia = default;

        if ([|trivia.Kind() != SyntaxKind.WhitespaceTrivia|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M()
    {
        SyntaxTrivia trivia = default;

        if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_LogicalOr_MultilineWithComment()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        if ([|node.Kind() == SyntaxKind.IfStatement|] // if
            || [|node.Kind() == SyntaxKind.WhileStatement|]) // while
        {
        }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        if (node.IsKind(SyntaxKind.IfStatement) // if
            || node.IsKind(SyntaxKind.WhileStatement)) // while
        {
        }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_LogicalOr_Parenthesized()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node, bool f)
    {
        if (([|node.Kind() == SyntaxKind.IfStatement|] || [|node.Kind() == SyntaxKind.WhileStatement|]) && f) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node, bool f)
    {
        if ((node.IsKind(SyntaxKind.IfStatement) || node.IsKind(SyntaxKind.WhileStatement)) && f) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_RedundantParentheses()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node, bool f)
    {
        if (([|node.Kind() == SyntaxKind.IfStatement|]) && f) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node, bool f)
    {
        if (node.IsKind(SyntaxKind.IfStatement) && f) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_NotEquals_RequiredParentheses()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        string s = ([|node.Kind() != SyntaxKind.IfStatement|]).ToString();
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        string s = (!node.IsKind(SyntaxKind.IfStatement)).ToString();
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_ConditionalAccess_NotEquals()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        if ([|node?.Kind() != SyntaxKind.IfStatement|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNode node)
    {
        if (!node.IsKind(SyntaxKind.IfStatement)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SyntaxNodeOrToken()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNodeOrToken nodeOrToken)
    {
        if ([|nodeOrToken.Kind() == SyntaxKind.IfStatement|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNodeOrToken nodeOrToken)
    {
        if (nodeOrToken.IsKind(SyntaxKind.IfStatement)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_NullableSyntaxToken()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxToken? value)
    {
        if (value?.Kind() == SyntaxKind.None || value?.Kind() != SyntaxKind.IfStatement) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_NullableSyntaxTrivia()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxTrivia? value)
    {
        if (value?.Kind() == SyntaxKind.None || value?.Kind() != SyntaxKind.IfStatement) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_NullableSyntaxNodeOrToken()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    void M(SyntaxNodeOrToken? value)
    {
        if (value?.Kind() == SyntaxKind.None || value?.Kind() != SyntaxKind.IfStatement) { }
    }
}
");
    }

    [Theory, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    [InlineData("CSharpSyntaxNode")]
    [InlineData("ExpressionSyntax")]
    [InlineData("StatementSyntax")]
    [InlineData("IdentifierNameSyntax")]
    public async Task Test_CSharpSyntaxNode(string typeName)
    {
        await VerifyDiagnosticAndFixAsync($@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

class C
{{
    void M({typeName} node)
    {{
        if ([|node.Kind() == SyntaxKind.IdentifierName|]) {{ }}
    }}
}}
", $@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

class C
{{
    void M({typeName} node)
    {{
        if (node.IsKind(SyntaxKind.IdentifierName)) {{ }}
    }}
}}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_CSharpSyntaxNode_ConditionalAccess_NotEquals()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

class C
{
    void M(ExpressionSyntax node)
    {
        if ([|node?.Kind() != SyntaxKind.IdentifierName|]) { }
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

class C
{
    void M(ExpressionSyntax node)
    {
        if (!node.IsKind(SyntaxKind.IdentifierName)) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_IsKindNotImported()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

class C
{
    void M(ExpressionSyntax node)
    {
        if (node.Kind() == SyntaxKind.IdentifierName) { }
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SingleLineComment()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node.Kind() // reason
            == SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind( // reason
            SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SingleLineComments()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node.Kind() // one
            == // two
            SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind( // one
                            // two
            SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_SingleLineComment_KindOnRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|SyntaxKind.IfStatement // reason
            == node.Kind()|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind( // reason
            SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_MultiLineComment()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node.Kind() /*a*/ == /*b*/ SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind(/*a*/ /*b*/ SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_MultiLineComment_KindOnRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|SyntaxKind.IfStatement /*a*/ == /*b*/ node.Kind()|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind(/*a*/ /*b*/ SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_CommentInParentheses()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return (/*a*/ [|node.Kind() != SyntaxKind.IfStatement|] /*b*/);
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return !node.IsKind(/*a*/ /*b*/ SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_CommentInReceiver()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node
            .Parent // parent
            .Kind() == SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node
            .Parent // parent
            .IsKind(SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_MultilineReceiver()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node
            .Ancestors()
            .First()
            .Kind() == SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node
            .Ancestors()
            .First()
            .IsKind(SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_MultilineReceiver_ConditionalAccess()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|node.Parent?
            .Kind() == SyntaxKind.IfStatement|];
    }
}
", @"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.Parent
            .IsKind(SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_Directive()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.Kind() ==
#if FOO
            SyntaxKind.IfStatement
#else
            SyntaxKind.WhileStatement
#endif
            ;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_DirectiveInParentheses()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return (node.Kind() == SyntaxKind.IfStatement
#if FOO
            || true
#endif
            );
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_ConditionalAccess_ComparedToNull()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node?.Kind() == null;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task TestNoDiagnostic_NonConstantKind()
    {
        await VerifyNoDiagnosticAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node, SyntaxKind kind)
    {
        return node.Kind() == kind;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_ConditionalAccess_MultiLineComment_KindOnRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|SyntaxKind.IfStatement /*a*/ == /*b*/ node?.Kind()|];
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind(/*a*/ /*b*/ SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_ConditionalAccess_SingleLineComment_KindOnRight()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return [|SyntaxKind.IfStatement // reason
            == node?.Kind()|];
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return node.IsKind( // reason
            SyntaxKind.IfStatement);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, CodeAnalysisDiagnosticIdentifiers.UseIsKindInsteadOfKindComparison)]
    public async Task Test_ConditionalAccess_CommentInParentheses()
    {
        await VerifyDiagnosticAndFixAsync(@"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return (/*a*/ [|node?.Kind() != SyntaxKind.IfStatement|] /*b*/);
    }
}
", @"
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class C
{
    bool M(SyntaxNode node)
    {
        return !node.IsKind(/*a*/ /*b*/ SyntaxKind.IfStatement);
    }
}
");
    }
}
