// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp.Analysis.ReturnTaskInsteadOfNull;
using Roslynator.CSharp.CodeFixes;
using Roslynator.Testing.CSharp;
using Xunit;

namespace Roslynator.CSharp.Analysis.Tests;

public class RCS1210ReturnCompletedTaskInsteadOfNullTests : AbstractCSharpDiagnosticVerifier<ReturnCompletedTaskInsteadOfNullAnalyzer, ReturnCompletedTaskInsteadOfNullCodeFixProvider>
{
    public override DiagnosticDescriptor Descriptor { get; } = DiagnosticRules.ReturnCompletedTaskInsteadOfNull;

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ReturnCompletedTaskInsteadOfNull)]
    public async Task Test_TaskOfT_Body()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Threading.Tasks;

class C
{
    Task<object> GetAsync()
    {
        return [|null|];
    }
}
", @"
using System.Threading.Tasks;

class C
{
    Task<object> GetAsync()
    {
        return Task.FromResult<object>(null);
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ReturnCompletedTaskInsteadOfNull)]
    public async Task Test_Task_Body()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Threading.Tasks;

class C
{
    Task GetAsync()
    {
        return [|null|];
    }
}
", @"
using System.Threading.Tasks;

class C
{
    Task GetAsync()
    {
        return Task.CompletedTask;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ReturnCompletedTaskInsteadOfNull)]
    public async Task Test_TaskOfT_ExpressionBody()
    {
        await VerifyDiagnosticAndFixAsync(@"
using System.Threading.Tasks;

class C
{
    Task<bool> GetAsync() => [|null|];
}
", @"
using System.Threading.Tasks;

class C
{
    Task<bool> GetAsync() => Task.FromResult(false);
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ReturnCompletedTaskInsteadOfNull)]
    public async Task Test_NullableTask()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

using System.Threading.Tasks;

class C
{
    Task? GetAsync()
    {
        return [|null|];
    }
}
", @"
#nullable enable

using System.Threading.Tasks;

class C
{
    Task? GetAsync()
    {
        return Task.CompletedTask;
    }
}
");
    }

    [Fact, Trait(Traits.Analyzer, DiagnosticIdentifiers.ReturnCompletedTaskInsteadOfNull)]
    public async Task Test_NullableTaskOfT()
    {
        await VerifyDiagnosticAndFixAsync(@"
#nullable enable

using System.Threading.Tasks;

class C
{
    Task<string?>? GetAsync()
    {
        return [|null|];
    }
}
", @"
#nullable enable

using System.Threading.Tasks;

class C
{
    Task<string?>? GetAsync()
    {
        return Task.FromResult<string?>(null);
    }
}
");
    }
}
