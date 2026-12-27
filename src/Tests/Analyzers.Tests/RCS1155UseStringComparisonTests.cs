// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1155UseStringComparisonTests : AbstractCSharpDiagnosticVerifier<InvocationExpressionAnalyzer, UseStringComparisonCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.UseStringComparison;

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    [InlineData("[|s.ToLower() == \"a\"|]")]
    [InlineData("[|s.ToUpper() != \"A\"|]")]
    [InlineData("[|\"a\" == s.ToLower()|]")]
    [InlineData("[|s.ToLower() == s.ToLower()|]")]
    [InlineData("[|s.ToLower().Equals(\"a\")|]")]
    [InlineData("[|s.ToLower().StartsWith(\"a\")|]")]
    [InlineData("[|s.ToLower().EndsWith(\"a\")|]")]
    [InlineData("[|s.ToLower().Contains(\"a\")|]")]
    [InlineData("[|s.ToLower().IndexOf(\"a\")|] == 0")]
    [InlineData("[|s.ToLower().LastIndexOf(\"a\")|] == 0")]
    [InlineData("[|s.ToLower().Contains(s.ToLower())|]")]
    [InlineData("[|string.Equals(s.ToLower(), \"a\")|]")]
    [InlineData("[|string.Equals(\"a\", s.ToLower())|]")]
    [InlineData("[|string.Equals(s.ToLower(), s.ToLower())|]")]
    public async Task Test_Lambda(string expression)
    {
        await VerifyDiagnosticAsync($$"""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IEnumerable<string> items)
    {
        var q = items.Where(s => {{expression}});
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    [InlineData("[|s.ToLower() == \"a\"|]")]
    [InlineData("[|s.ToUpper() != \"A\"|]")]
    [InlineData("[|\"a\" == s.ToLower()|]")]
    [InlineData("[|s.ToLower() == s.ToLower()|]")]
    [InlineData("[|s.ToLower().Equals(\"a\")|]")]
    [InlineData("[|s.ToLower().StartsWith(\"a\")|]")]
    [InlineData("[|s.ToLower().EndsWith(\"a\")|]")]
    [InlineData("[|s.ToLower().Contains(\"a\")|]")]
    [InlineData("[|s.ToLower().IndexOf(\"a\")|] == 0")]
    [InlineData("[|s.ToLower().LastIndexOf(\"a\")|] == 0")]
    [InlineData("[|s.ToLower().Contains(s.ToLower())|]")]
    [InlineData("[|string.Equals(s.ToLower(), \"a\")|]")]
    [InlineData("[|string.Equals(\"a\", s.ToLower())|]")]
    [InlineData("[|string.Equals(s.ToLower(), s.ToLower())|]")]
    public async Task Test_QueryExpression(string expression)
    {
        await VerifyDiagnosticAsync($$"""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IEnumerable<string> items)
    {
        var q = from s in items where {{expression}} select s;
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    [InlineData("s.ToLower() == \"a\"")]
    [InlineData("s.ToUpper() != \"A\"")]
    [InlineData("\"a\" == s.ToLower()")]
    [InlineData("s.ToLower() == s.ToLower()")]
    [InlineData("s.ToLower().Equals(\"a\")")]
    [InlineData("s.ToLower().StartsWith(\"a\")")]
    [InlineData("s.ToLower().EndsWith(\"a\")")]
    [InlineData("s.ToLower().Contains(\"a\")")]
    [InlineData("s.ToLower().IndexOf(\"a\") == 0")]
    [InlineData("s.ToLower().LastIndexOf(\"a\") == 0")]
    [InlineData("s.ToLower().Contains(s.ToLower())")]
    [InlineData("string.Equals(s.ToLower(), \"a\")")]
    [InlineData("string.Equals(\"a\", s.ToLower())")]
    [InlineData("string.Equals(s.ToLower(), s.ToLower())")]
    public async Task TestNoDiagnostic_ExpressionTree_Lambda(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IQueryable<string> items)
    {
        var q = items.Where(s => {{expression}});
    }
}
""");
    }

    [Theory, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    [InlineData("s.ToLower() == \"a\"")]
    [InlineData("s.ToUpper() != \"A\"")]
    [InlineData("\"a\" == s.ToLower()")]
    [InlineData("s.ToLower() == s.ToLower()")]
    [InlineData("s.ToLower().Equals(\"a\")")]
    [InlineData("s.ToLower().StartsWith(\"a\")")]
    [InlineData("s.ToLower().EndsWith(\"a\")")]
    [InlineData("s.ToLower().Contains(\"a\")")]
    [InlineData("s.ToLower().IndexOf(\"a\") == 0")]
    [InlineData("s.ToLower().LastIndexOf(\"a\") == 0")]
    [InlineData("s.ToLower().Contains(s.ToLower())")]
    [InlineData("string.Equals(s.ToLower(), \"a\")")]
    [InlineData("string.Equals(\"a\", s.ToLower())")]
    [InlineData("string.Equals(s.ToLower(), s.ToLower())")]
    public async Task TestNoDiagnostic_ExpressionTree_QueryExpression(string expression)
    {
        await VerifyNoDiagnosticAsync($$"""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IQueryable<string> items)
    {
        var q = from s in items where {{expression}} select s;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task TestNoDiagnostic_ExpressionTree_QueryExpression_OtherClauses()
    {
        await VerifyNoDiagnosticAsync("""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IQueryable<string> items)
    {
        var q1 = from s in items select s.ToLower() == "a";
        var q2 = from s in items orderby s.ToLower() == "a", s.ToUpper() == "A" descending select s;
        var q3 = from s in items group s by s.ToLower() == "a";
        var q4 = from s in items let x = s.ToLower() == "a" select x;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task TestNoDiagnostic_ExpressionTree_LocalVariable()
    {
        await VerifyNoDiagnosticAsync("""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M()
    {
        Expression<Func<string, bool>> e = s => s.ToLower() == "a";
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task TestNoDiagnostic_ExpressionTree_NestedLambda()
    {
        await VerifyNoDiagnosticAsync("""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IQueryable<List<string>> items)
    {
        var q = items.Where(f => f.Any(s => s.ToLower() == "a"));
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task Test_DelegateLocalVariable()
    {
        await VerifyDiagnosticAsync("""
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M()
    {
        Func<string, bool> f = s => [|s.ToLower() == "a"|];
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task Test_CollectionExpression()
    {
        await VerifyDiagnosticAsync("""
using System.Collections.Generic;
using System.Linq;

class C
{
    void M(string s, IEnumerable<string> items)
    {
        bool[] x = [[|s.ToLower() == "a"|]];
        bool[] y = [.. items.Select(f => [|f.ToLower() == "a"|])];
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task Test_QueryContinuation()
    {
        await VerifyDiagnosticAsync("""
using System.Collections.Generic;
using System.Linq;

class C
{
    void M(IEnumerable<string> items)
    {
        var q = from s in items group s by s into g where [|g.Key.ToLower() == "a"|] select g;
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.UseStringComparison)]
    public async Task Test_PrimaryConstructorBaseType()
    {
        await VerifyDiagnosticAsync("""
using System.Collections.Generic;
using System.Linq;

class B(bool value)
{
    public bool Value { get; } = value;
}

class C(string s) : B([|s.ToLower() == "a"|])
{
}
""");
    }
}
