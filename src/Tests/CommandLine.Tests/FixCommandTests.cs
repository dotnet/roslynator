// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Roslynator.CodeFixes;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FixCommandTests
{
    private static readonly DiagnosticInfo _diagnostic = DiagnosticInfo.Create(
        Diagnostic.Create(
            new DiagnosticDescriptor("TEST0001", "Title", "Message", "Category", DiagnosticSeverity.Warning, isEnabledByDefault: true),
            Location.None));

    [Fact]
    public static void GetCommandStatus_CompilerError_NotSuccess()
    {
        Assert.Equal(CommandStatus.NotSuccess, GetCommandStatus(new ProjectFixResult(ProjectFixKind.CompilerError)));
    }

    [Fact]
    public static void GetCommandStatus_CompilerErrorAfterFixedDiagnostic_NotSuccess()
    {
        Assert.Equal(
            CommandStatus.NotSuccess,
            GetCommandStatus(new ProjectFixResult(ProjectFixKind.CompilerError, fixedDiagnostics: [_diagnostic])));
    }

    [Fact]
    public static void GetCommandStatus_CompilerErrorInLastProject_NotSuccess()
    {
        Assert.Equal(
            CommandStatus.NotSuccess,
            GetCommandStatus(
                new ProjectFixResult(ProjectFixKind.Success, fixedDiagnostics: [_diagnostic]),
                ProjectFixResult.Skipped,
                new ProjectFixResult(ProjectFixKind.CompilerError)));
    }

    [Fact]
    public static void GetCommandStatus_UnfixedDiagnostic_NotSuccess()
    {
        Assert.Equal(
            CommandStatus.NotSuccess,
            GetCommandStatus(new ProjectFixResult(ProjectFixKind.Success, unfixedDiagnostics: [_diagnostic])));
    }

    [Fact]
    public static void GetCommandStatus_NoCompilerErrorAndNoUnfixedDiagnostic_Success()
    {
        Assert.Equal(
            CommandStatus.Success,
            GetCommandStatus(
                new ProjectFixResult(ProjectFixKind.Success, fixedDiagnostics: [_diagnostic], unfixableDiagnostics: [_diagnostic]),
                new ProjectFixResult(ProjectFixKind.NoFixers),
                ProjectFixResult.Skipped));
    }

    private static CommandStatus GetCommandStatus(params ProjectFixResult[] results)
    {
        return FixCommand.GetCommandStatus(results.ToImmutableArray());
    }
}
