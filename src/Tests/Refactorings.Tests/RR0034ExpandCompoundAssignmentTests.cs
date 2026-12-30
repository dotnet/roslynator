// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Refactorings.Tests;

public class RR0034ExpandCompoundAssignmentTests : AbstractCSharpRefactoringVerifier
{
    public override string RefactoringId { get; } = RefactoringIdentifiers.ExpandCompoundAssignment;

    [Theory, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCompoundAssignment)]
    [InlineData("*= b + c", "* (b + c)")]
    [InlineData("/= b / c", "/ (b / c)")]
    [InlineData("*= b", "* b")]
    public async Task TestPreserveRightOperandGrouping(string assignment, string expression)
    {
        await VerifyRefactoringAsync($$"""
class C
{
    int M(int a, int b, int c)
    {
        a [||]{{assignment}};
        return a;
    }
}
""", $$"""
class C
{
    int M(int a, int b, int c)
    {
        a = a {{expression}};
        return a;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCompoundAssignment)]
    public async Task TestNoRefactoring_PreprocessorDirectives()
    {
        await VerifyNoRefactoringAsync("""
class C
{
    int M(int a, int b, int c)
    {
        a [||]*=
#if DEBUG
            b +
#else
            b -
#endif
            c;
        return a;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCompoundAssignment)]
    public async Task TestNoRefactoring_PreprocessorDirectives_LeadingDirective()
    {
        await VerifyNoRefactoringAsync("""
class C
{
    int M(int a, int b, int c)
    {
#if true
        a [||]*=
#if DEBUG
            b +
#else
            b -
#endif
            c;
#endif
        return a;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.ExpandCompoundAssignment)]
    public async Task Test_LeadingDirective()
    {
        await VerifyRefactoringAsync("""
class C
{
    int M(int a, int b, int c)
    {
#if true
        a [||]*= b + c;
#endif
        return a;
    }
}
""", """
class C
{
    int M(int a, int b, int c)
    {
#if true
        a = a * (b + c);
#endif
        return a;
    }
}
""", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }
}
