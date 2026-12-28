// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.Testing;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1269ComparedTypeDoesNotImplementIComparableTests : AbstractCSharpDiagnosticVerifier<ComparedTypeDoesNotImplementIComparableAnalyzer, EmptyCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.ComparedTypeDoesNotImplementIComparable;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_MinAndMax()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = items.[|Min|]();
        var x2 = items.[|Max|]();
        var x3 = items.[|Min|](f => f.Price);
        var x4 = items.[|Max|](f => f.Price);
    }
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_MinByAndMaxBy()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = items.[|MinBy|](f => f.Price);
        var x2 = items.[|MaxBy|](f => f.Price);
    }
}

record Item(int Id, Price Price);

record Price(decimal Value);
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_Order()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = items.[|Order|]();
        var x2 = items.[|OrderDescending|]();
    }
}

class Item
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_OrderByAndThenBy()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = items.[|OrderBy|](f => f.Price);
        var x2 = items.[|OrderByDescending|](f => f.Price);
        var x3 = items.OrderBy(f => f.Id).[|ThenBy|](f => f.Price);
        var x4 = items.OrderBy(f => f.Id).[|ThenByDescending|](f => f.Price);
    }
}

class Item
{
    public int Id { get; }

    public Price Price { get; }
}

struct Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_StaticInvocation()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = Enumerable.[|MinBy|](items, f => f.Price);
        var x2 = Enumerable.[|Order|](items);
    }
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_ConditionalAccess()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M(List<Item> items)
    {
        var x = items?.[|OrderBy|](f => f.Price);
    }
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task Test_NullableValueType()
    {
        await VerifyDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x = items.[|OrderBy|](f => f.Price);
    }
}

class Item
{
    public Price? Price { get; }
}

struct Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task TestNoDiagnostic_ComparableTypes()
    {
        await VerifyNoDiagnosticAsync(@"
using System;
using System.Collections.Generic;
using System.Linq;

class C
{
    void M()
    {
        var items = new List<Item>();

        var x1 = items.OrderBy(f => f.Id);
        var x2 = items.OrderBy(f => f.Name);
        var x3 = items.OrderBy(f => f.NullableId);
        var x4 = items.OrderBy(f => f.Kind);
        var x5 = items.OrderBy(f => f.GenericComparable);
        var x6 = items.OrderBy(f => f.NonGenericComparable);
        var x7 = items.OrderBy(f => f.DerivedComparable);
        var x8 = items.OrderBy(f => (f.Id, f.Name));
        var x9 = items.MinBy(f => f.Date);
        var x10 = items.Min(f => f.Id);
        var x11 = items.Select(f => f.Id).Max();
        var x12 = items.Select(f => f.GenericComparable).Order();
        var x13 = items.Select(f => f.NullableId).Min();
    }
}

enum Kind
{
    A,
    B,
}

class Item
{
    public int Id { get; }

    public string Name { get; }

    public int? NullableId { get; }

    public Kind Kind { get; }

    public DateTime Date { get; }

    public GenericComparable GenericComparable { get; }

    public NonGenericComparable NonGenericComparable { get; }

    public DerivedComparable DerivedComparable { get; }
}

class GenericComparable : IComparable<GenericComparable>
{
    public int CompareTo(GenericComparable other) => 0;
}

struct NonGenericComparable : IComparable
{
    public int CompareTo(object obj) => 0;
}

class DerivedComparable : GenericComparable
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task TestNoDiagnostic_ExplicitComparer()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M(IComparer<Item> itemComparer, IComparer<Price> priceComparer)
    {
        var items = new List<Item>();

        var x1 = items.Min(itemComparer);
        var x2 = items.Order(itemComparer);
        var x3 = items.MinBy(f => f.Price, priceComparer);
        var x4 = items.OrderBy(f => f.Price, priceComparer);
        var x5 = items.OrderBy(f => f.Price, priceComparer).ThenBy(f => f.Price, priceComparer);
    }
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task TestNoDiagnostic_TypeMayBeComparable()
    {
        await VerifyNoDiagnosticAsync(@"
using System.Collections.Generic;
using System.Linq;

class C
{
    void M<T>(List<Item> items, List<T> values)
    {
        var x1 = items.OrderBy(f => f.Object);
        var x2 = items.OrderBy(f => f.Dynamic);
        var x3 = items.OrderBy(f => f.Interface);
        var x4 = items.OrderBy(f => f.Abstract);
        var x5 = values.Order();
        var x6 = values.OrderBy(f => f);
    }
}

class Item
{
    public object Object { get; }

    public dynamic Dynamic { get; }

    public IPrice Interface { get; }

    public PriceBase Abstract { get; }
}

interface IPrice
{
}

abstract class PriceBase
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task TestNoDiagnostic_NotEnumerableMethod()
    {
        await VerifyNoDiagnosticAsync(@"
using System;
using System.Collections.Generic;
using System.Linq;

class C
{
    void M(List<Item> items, IQueryable<Item> query)
    {
        var x1 = query.OrderBy(f => f.Price);
        var x2 = items.OrderBy(f => f.Price, 0);
    }
}

static class Extensions
{
    public static IEnumerable<T> OrderBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector, int value) => source;
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ComparedTypeDoesNotImplementIComparable)]
    public async Task TestNoDiagnostic_ExpressionTree()
    {
        await VerifyNoDiagnosticAsync(@"
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

class C
{
    void M(IQueryable<Customer> query)
    {
        var x1 = query.Select(f => f.Items.OrderBy(i => i.Price).First());
        var x2 = query.Select(f => f.Items.MinBy(i => i.Price));
        var x3 = from f in query select f.Items.Max(i => i.Price);

        Expression<Func<Customer, IEnumerable<Item>>> x4 = f => f.Items.Order();
    }
}

class Customer
{
    public List<Item> Items { get; }
}

class Item
{
    public Price Price { get; }
}

class Price
{
}
");
    }
}
