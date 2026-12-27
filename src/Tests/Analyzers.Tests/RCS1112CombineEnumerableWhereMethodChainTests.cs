// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1112CombineEnumerableWhereMethodChainTests : AbstractCSharpDiagnosticVerifier<InvocationExpressionAnalyzer, InvocationExpressionCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.CombineEnumerableWhereMethodChain;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.CombineEnumerableWhereMethodChain)]
    public async Task Test()
    {
        await VerifyDiagnosticAndFixAsync("""
using System.Collections.Generic;
using System.Linq;

class C
{
    IEnumerable<int> M(IEnumerable<int> items)
    {
        return items.[|Where(f => f > 0).Where(f => f < 9)|];
    }
}
""", """
using System.Collections.Generic;
using System.Linq;

class C
{
    IEnumerable<int> M(IEnumerable<int> items)
    {
        return items.Where(f => f > 0 && f < 9);
    }
}
""");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.CombineEnumerableWhereMethodChain)]
    public async Task TestNoDiagnostic_PredicateWithIndex()
    {
        await VerifyNoDiagnosticAsync("""
using System.Collections.Generic;
using System.Linq;

class C
{
    IEnumerable<int> M(IEnumerable<int> items)
    {
        return items.Where((f, i) => i > 0).Where((f, i) => i > 0);
    }
}
""");
    }
}
