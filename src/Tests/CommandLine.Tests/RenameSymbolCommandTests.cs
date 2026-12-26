// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CommandLine.Rename;
using Roslynator.Rename;
using Xunit;

namespace Roslynator.CommandLine.Tests;

// Tests replace Console.In so they must stay in one class to not run in parallel.
public static class RenameSymbolCommandTests
{
    [Theory]
    [InlineData("n,n,n,n", "class A { } class B { }", "class A { } class B { }")]
    [InlineData("na", "class A { } class B { }", "class A { } class B { }")]
    [InlineData("ya", "class A_new { } class B_new { }", "class A_new { } class B_new { }")]
    [InlineData("y,y,na", "class A_new { } class B_new { }", "class A { } class B { }")]
    [InlineData("", "class A { } class B { }", "class A { } class B { }")]
    public static async Task Ask_AnswerToAllAppliesToAllProjects(string answers, string expected1, string expected2)
    {
        RenameSymbolCommand command = CreateCommand();
        using var reader = new StringReader(answers.Replace(',', '\n'));

        await WithInputAsync(reader, async () =>
        {
            Assert.Equal(expected1, await ExecuteAsync(command));
            Assert.Equal(expected2, await ExecuteAsync(command));
        });
    }

    [Fact]
    public static async Task Ask_CancellationInterruptsPrompt()
    {
        using var reader = new BlockingReader();
        using var cts = new CancellationTokenSource();

        await WithInputAsync(reader, async () =>
        {
            Task task = Task.Run(() => ExecuteAsync(CreateCommand(), cts.Token));

            Assert.True(reader.Reading.Wait(TimeSpan.FromSeconds(60)));
            await cts.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(TimeSpan.FromSeconds(60)));
        });
    }

    private static async Task WithInputAsync(TextReader reader, Func<Task> action)
    {
        TextReader original = Console.In;
        Console.SetIn(reader);

        try
        {
            await action();
        }
        finally
        {
            Console.SetIn(original);
        }
    }

    private static RenameSymbolCommand CreateCommand()
    {
        return new(
            new RenameSymbolCommandLineOptions() { Ask = true },
            projectFilter: default,
            fileSystemFilter: null,
            scopeFilter: RenameScopeFilter.Type,
            errorResolution: CliCompilationErrorResolution.None,
            ignoredCompilerDiagnostics: null,
            codeContext: -1,
            predicate: symbol => symbol.Name.Length == 1,
            getNewName: symbol => symbol.Name + "_new");
    }

    private static async Task<string> ExecuteAsync(RenameSymbolCommand command, CancellationToken cancellationToken = default)
    {
        using var workspace = new AdhocWorkspace();
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "Test",
            "Test",
            LanguageNames.CSharp,
            filePath: "Test.csproj",
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) }));
        Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From("class A { } class B { }"));

        await command.ExecuteAsync(new ProjectOrSolution(document.Project), cancellationToken);

        return (await workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync(CancellationToken.None)).ToString();
    }

    private sealed class BlockingReader : TextReader
    {
        private readonly ManualResetEventSlim _released = new();

        public ManualResetEventSlim Reading { get; } = new();

        public override string ReadLine()
        {
            Reading.Set();
            _released.Wait();
            return null;
        }

        protected override void Dispose(bool disposing)
        {
            _released.Set();
            base.Dispose(disposing);
        }
    }
}
