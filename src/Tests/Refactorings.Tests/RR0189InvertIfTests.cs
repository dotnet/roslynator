// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Refactorings.Tests;

public class RR0189InvertIfTests : AbstractCSharpRefactoringVerifier
{
    public override string RefactoringId { get; } = RefactoringIdentifiers.InvertIf;

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_SingleStatement()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        {
            [||]if (f)
            {
                return;
            }

            M();
        }
    }
}
", @"
class C
{
    void M(bool f = false)
    {
        {
            if (!f)
            {
                M();
            }
            else
            {
                return;
            }
        }
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_Return_Recursive()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        [||]if (f1)
        {
            return;
        }

        if (f2)
        {
            return;
        }

        if (f3)
        {
            return;
        }

        M();
    }
}
", @"
class C
{
    void M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        if (!f1)
        {
            if (!f2)
            {
                if (!f3)
                {
                    M();
                }
            }
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_ReturnBool_Recursive()
    {
        await VerifyRefactoringAsync(@"
class C
{
    bool M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        [||]if (f1)
        {
            M(f1);
            return f1;
        }

        if (f2)
        {
            M(f1);
            M(f1, f2);
            return f2;
        }

        if (f3)
        {
            M(f1);
            M(f1, f2);
            M(f1, f2, f3);
            return f3;
        }

        return true;
    }
}
", @"
class C
{
    bool M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        if (!f1)
        {
            if (!f2)
            {
                if (!f3)
                {
                    return true;
                }
                M(f1);
                M(f1, f2);
                M(f1, f2, f3);
                return f3;
            }
            M(f1);
            M(f1, f2);
            return f2;
        }
        M(f1);
            return f1;
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_MultipleStatementsInIf_Recursive()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        [||]if (f1)
        {
            M1();
            return;
        }

        if (f2)
        {
            M2();
            return;
        }

        if (f3)
        {
            M3();
            return;
        }

        M();
    }

    void M1() => M();
    void M2() => M();
    void M3() => M();
}
", @"
class C
{
    void M(bool f1 = false, bool f2 = false, bool f3 = false)
    {
        if (!f1)
        {
            if (!f2)
            {
                if (!f3)
                {
                    M();
                }
                else
                {
                    M3();
                }
            }
            else
            {
                M2();
            }
        }
        else
        {
            M1();
        }
    }

    void M1() => M();
    void M2() => M();
    void M3() => M();
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_SingleStatement_LastStatementIsRedundant()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
        {
            return;
        }

        M();
    }
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M();
        }
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_EmbeddedStatement()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
            return;

        M();
    }
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M();
        }
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_MultipleStatementInIf()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
        {
            M();
            return;
        }

        M2();
    }

    void M2() => M();
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M2();
        }
        else
        {
            M();
        }
    }

    void M2() => M();
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_MultipleStatementAfterIf()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
        {
            return;
        }

        M();
        M2();
    }

    void M2() => M();
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M();
            M2();
        }
    }

    void M2() => M();
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_MultipleStatements_LocalFunction()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
        {
            M();
            return;
        }

        M2();
        M3();

        void LF() => LF();
    }

    void M2() => M();
    void M3() => M();
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M2();
            M3();
        }
        else
        {
            M();
        }

        void LF() => LF();
    }

    void M2() => M();
    void M3() => M();
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_LastStatementIsJumpStatement()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool f = false)
    {
        [||]if (f)
        {
            M();
            return;
        }

        M2();
        return;
    }

    void M2() => M();
}
", @"
class C
{
    void M(bool f = false)
    {
        if (!f)
        {
            M2();
            return;
        }
        M();
    }

    void M2() => M();
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_InvertIsPattern()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M()
    {
        object x = null;

        [||]if (x is string s)
        {
            return;
        }

        M();
    }
}
", @"
class C
{
    void M()
    {
        object x = null;

        if (x is not string s)
        {
            M();
        }
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task TestNoRefactoring_NotTopmostIf()
    {
        await VerifyNoRefactoringAsync(@"
class C
{
    void M()
    {
        bool f = false, f2 = false;

        if (f)
        {
            return;
        }
        else [||]if (f2)
        {
            return;
        }

        M();
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_ContinueThenBreak()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            [||]if (a)
            {
                continue;
            }

            if (b)
            {
                break;
            }

            M(a, b, rows);
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            if (!a)
            {
                if (!b)
                {
                    M(a, b, rows);
                }
                else
                {
                    break;
                }
            }
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_ContinueThenReturn()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            [||]if (a)
            {
                continue;
            }

            if (b)
            {
                return;
            }

            M(a, b, rows);
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            if (!a)
            {
                if (!b)
                {
                    M(a, b, rows);
                }
                else
                {
                    return;
                }
            }
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_StatementBeforeContinue()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            [||]if (a)
            {
                M(b, a, rows);
                continue;
            }

            if (b)
            {
                continue;
            }

            M(a, b, rows);
            continue;
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            if (!a)
            {
                if (!b)
                {
                    M(a, b, rows);
                    continue;
                }
                continue;
            }
            M(b, a, rows);
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_BreakThenContinue()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            [||]if (a)
            {
                break;
            }

            if (b)
            {
                continue;
            }

            M(a, b, rows);
            break;
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        foreach (int[] row in rows)
        {
            if (!a)
            {
                if (!b)
                {
                    M(a, b, rows);
                    break;
                }
                continue;
            }
            break;
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }

#if ROSLYN_TEST_5_9_OR_GREATER
    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_ContinueWithLabel()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        outer:
        foreach (int[] row in rows)
        {
            foreach (int value in row)
            {
                [||]if (a)
                {
                    continue outer;
                }

                M(a, b, rows);
            }
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        outer:
        foreach (int[] row in rows)
        {
            foreach (int value in row)
            {
                if (!a)
                {
                    M(a, b, rows);
                }
                else
                {
                    continue outer;
                }
            }
        }
    }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_ContinueThenContinueWithLabel()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        outer:
        foreach (int[] row in rows)
        {
            foreach (int value in row)
            {
                [||]if (a)
                {
                    continue;
                }

                if (b)
                {
                    continue outer;
                }

                M(a, b, rows);
            }
        }
    }
}
", @"
class C
{
    void M(bool a, bool b, int[][] rows)
    {
        outer:
        foreach (int[] row in rows)
        {
            foreach (int value in row)
            {
                if (!a)
                {
                    if (!b)
                    {
                        M(a, b, rows);
                    }
                    else
                    {
                        continue outer;
                    }
                }
            }
        }
    }
}
", equivalenceKey: InvertIfRefactoring.RecursiveRefactoringIdentifier);
    }
#endif

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task TestNoRefactoring_Recursive_ConflictingLocalVariables()
    {
        await VerifyNoRefactoringAsync(@"
class C
{
    void M(bool p, bool q, bool r)
    {
        [||]if (r)
        {
            if (p)
            {
                var x = 1;
                M2(x);
            }

            if (q)
            {
                var x = 2;
                M2(x);
            }
        }
    }

    void M2(int value) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_StopBeforeConflictingLocalVariables()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, bool p, bool q)
    {
        [||]if (a)
        {
            if (b)
            {
                if (p)
                {
                    int x = 1;
                    M2(x);
                }

                if (q)
                {
                    int x = 2;
                    M2(x);
                }
            }
        }
    }

    void M2(int value) { }
}
", @"
class C
{
    void M(bool a, bool b, bool p, bool q)
    {
        if (!a)
        {
            return;
        }

        if (!b)
        {
            return;
        }

        if (p)
        {
            int x = 1;
            M2(x);
        }

        if (q)
        {
            int x = 2;
            M2(x);
        }
    }

    void M2(int value) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task TestNoRefactoring_NestedIf_ConflictingLocalVariables()
    {
        await VerifyNoRefactoringAsync(@"
class C
{
    void M(bool p, bool q, bool r)
    {
        if (r)
        {
            if (p)
            {
                var x = 1;
                M2(x);
            }

            [||]if (q)
            {
                var x = 2;
                M2(x);
            }
        }
    }

    void M2(int value) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_SwitchSection()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(int i, bool a, bool b)
    {
        switch (i)
        {
            case 1:
                [||]if (a)
                {
                    if (b)
                    {
                        M2();
                    }
                }

                break;
        }
    }

    void M2() { }
}
", @"
class C
{
    void M(int i, bool a, bool b)
    {
        switch (i)
        {
            case 1:
                if (!a)
                {
                    break;
                }

                if (!b)
                {
                    break;
                }

                M2();

                break;
        }
    }

    void M2() { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_PreserveCommentsNextToBraces()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b)
    { // start
        [||]if (a)
        {
            if (b)
            {
                M2();
            }
        }
    } // end

    void M2() { }
}
", @"
class C
{
    void M(bool a, bool b)
    { // start
        if (!a)
        {
            return;
        }

        if (!b)
        {
            return;
        }

        M2();
    } // end

    void M2() { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_PreserveCommentsNextToBraces_ThreeLevels()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b, bool c)
    { // method start
        [||]if (a)
        { // a start
            if (b)
            { // b start
                if (c)
                { // c start
                    M2();
                } // c end
            } // b end
        } // a end
    } // method end

    void M2() { }
}
", @"
class C
{
    void M(bool a, bool b, bool c)
    { // method start
        if (!a)
        { // a start
            return;
        } // a end

        if (!b)
        { // b start
            return;
        } // b end

        if (!c)
        { // c start
            return;
        } // c end

        M2();
    } // method end

    void M2() { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_LastStatementFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a)
    {
        [||]if (a)
        {
            M2();
            return;
        }

        M3(1); // comment
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a)
    {
        if (!a)
        {
            M3(1); // comment
        }
        else
        {
            M2();
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_MultipleStatements_LastStatementFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a)
    {
        [||]if (a)
        {
            M2();
            return;
        }

        M3(1); // comment 1
        M3(2); // comment 2
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a)
    {
        if (!a)
        {
            M3(1); // comment 1
            M3(2); // comment 2
        }
        else
        {
            M2();
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_EmbeddedStatement_LastStatementFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a)
    {
        [||]if (a)
            return;

        M3(1); // comment
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a)
    {
        if (!a)
        {
            M3(1); // comment
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_LastStatementIsReturnFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a)
    {
        [||]if (a)
        {
            M2();
            return;
        }

        M3(1);
        return; // comment
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a)
    {
        if (!a)
        {
            M3(1);
            return; // comment
        }
        M2();
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_Loop_LastStatementIsContinueFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a)
    {
        while (true)
        {
            [||]if (a)
            {
                M2();
                break;
            }

            M3(1);
            continue; // comment
        }
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a)
    {
        while (true)
        {
            if (!a)
            {
                M3(1);
                continue; // comment
            }
            M2();
                break;
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_If_SwitchSection_LastStatementIsBreakFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, int i)
    {
        switch (i)
        {
            case 0:
                [||]if (a)
                {
                    M2();
                    return;
                }

                M3(1);
                break; // comment
        }
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a, int i)
    {
        switch (i)
        {
            case 0:
                if (!a)
                {
                    M3(1);
                    break; // comment
                }
                M2();
                    return;
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId));
    }

    [Fact, Trait(Traits.Refactoring, RefactoringIdentifiers.InvertIf)]
    public async Task Test_Recursive_LastStatementFollowedByComment()
    {
        await VerifyRefactoringAsync(@"
class C
{
    void M(bool a, bool b)
    {
        [||]if (a)
        {
            return;
        }

        if (b)
        {
            return;
        }

        M3(1); // comment
    }

    void M2() { }

    void M3(int i) { }
}
", @"
class C
{
    void M(bool a, bool b)
    {
        if (!a)
        {
            if (!b)
            {
                M3(1); // comment
            }
        }
    }

    void M2() { }

    void M3(int i) { }
}
", equivalenceKey: EquivalenceKey.Create(RefactoringId, "Recursive"));
    }
}
