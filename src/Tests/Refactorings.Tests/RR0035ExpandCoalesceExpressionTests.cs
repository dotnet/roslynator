// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Refactorings.Tests;

public class RR0035ExpandCoalesceExpressionTests : AbstractCSharpRefactoringVerifier
{
    public override string RefactoringId { get; } = RefactoringIdentifiers.ExpandCoalesceExpression;

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    public async Task TestNoRefactoring_ExpansionChangesResultType()
    {
        await VerifyNoRefactoringAsync("""
class C
{
    void M(byte? value)
    {
        byte result = value [||]?? 5;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    [InlineData("(int a, int b)?", "(int c, int d)")]
    [InlineData("(int a, (int b, int c) d)?", "(int a, (int e, int f) d)")]
    [InlineData("List<object>", "List<dynamic>")]
    [InlineData("A", "B")]
    public async Task TestNoRefactoring_ConditionalExpressionHasDifferentType(string leftType, string rightType)
    {
        await VerifyNoRefactoringAsync($$"""
using System.Collections.Generic;

class C
{
    void M({{leftType}} left, {{rightType}} right)
    {
        var result = left [||]?? right;
    }
}

class A
{
    public static implicit operator B(A value) => new();
}

class B
{
    public static implicit operator A(B value) => new();
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    [InlineData("int", "30")]
    [InlineData("long", "4_000_000_000L")]
    [InlineData("var", "30")]
    [InlineData("int?", "30")]
    [InlineData("int", "throw new System.InvalidOperationException()")]
    public async Task Test_NullableValueType(string type, string fallback)
    {
        await VerifyRefactoringAsync($$"""
class C
{
    void M(int? value)
    {
        {{type}} result = value [||]?? {{fallback}};
    }
}
""", $$"""
class C
{
    void M(int? value)
    {
        {{type}} result = (value != null) ? value.GetValueOrDefault() : {{fallback}};
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    public async Task Test_NullableValueType_AsExpression()
    {
        await VerifyRefactoringAsync("""
class C
{
    void M(object value)
    {
        int result = value as int? [||]?? 30;
    }
}
""", """
class C
{
    void M(object value)
    {
        int result = (value is int?) ? ((int?)value).GetValueOrDefault() : 30;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    [InlineData("s?.Length [||]?? 4", "(s?.Length != null) ? (s?.Length).GetValueOrDefault() : 4")]
    [InlineData("(Next() [||]?? 0) > 3", "((Next() != null) ? Next().GetValueOrDefault() : 0) > 3")]
    public async Task Test_NullableValueType_LeftIsNotVariable(string source, string expected)
    {
        await VerifyRefactoringAsync($$"""
class C
{
    int? Next() => null;

    void M(string s)
    {
        var result = {{source}};
    }
}
""", $$"""
class C
{
    int? Next() => null;

    void M(string s)
    {
        var result = {{expected}};
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    [InlineData("$\"{s [||]?? \"x\"}\"", "$\"{((s != null) ? s : \"x\")}\"")]
    [InlineData("s ?? t [||]?? \"x\"", "s ?? ((t != null) ? t : \"x\")")]
    [InlineData("b [||]?? false ? 1 : 2", "((b != null) ? b.GetValueOrDefault() : false) ? 1 : 2")]
    public async Task Test_ParenthesizedConditionalExpression(string source, string expected)
    {
        await VerifyRefactoringAsync($$"""
class C
{
    void M(string s, string t, bool? b)
    {
        var result = {{source}};
    }
}
""", $$"""
class C
{
    void M(string s, string t, bool? b)
    {
        var result = {{expected}};
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCoalesceExpression)]
    [InlineData("string", "string", "fallback")]
    [InlineData("int?", "int?", "fallback")]
    [InlineData("int?", "object", "fallback")]
    [InlineData("string", "string", "throw new System.InvalidOperationException()")]
    public async Task Test_ExpansionPreservesResultType(string leftType, string fallbackType, string fallback)
    {
        await VerifyRefactoringAsync($$"""
class C
{
    {{fallbackType}} M({{leftType}} value, {{fallbackType}} fallback)
    {
        return value [||]?? {{fallback}};
    }
}
""", $$"""
class C
{
    {{fallbackType}} M({{leftType}} value, {{fallbackType}} fallback)
    {
        return (value != null) ? value : {{fallback}};
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }
}
