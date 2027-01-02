// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class RemoveSymbolCommandTests : IDisposable
{
    private const string UnusedMethod = "private static void Unused() { }";

    // Class with an entry point is not reported as unused.
    private const string Source = $"class C {{ static void Main() {{ Used(); }} static void Used() {{ }} {UnusedMethod} }}";

    private readonly string _directoryPath = Directory.CreateTempSubdirectory("roslynator").FullName;

    private readonly string _filePath;

    public RemoveSymbolCommandTests()
    {
        _filePath = Path.Combine(_directoryPath, "C.cs");

        File.WriteAllText(_filePath, Source);

        File.WriteAllText(
            Path.Combine(_directoryPath, "A.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
    }

    public void Dispose()
    {
        Directory.Delete(_directoryPath, recursive: true);
    }

    [Theory]
    [InlineData("symbol", "remove", "A.csproj", "--unused")]
    [InlineData("symbol", "find", "A.csproj", "--unused", "--remove")]
    [InlineData("find-symbol", "A.csproj", "--unused", "--remove")]
    public async Task Remove_UnusedSymbolRemoved(params string[] args)
    {
        (int exitCode, string output, string error) = await RunAsync(args);

        Assert.True(exitCode == 0, output + error);
        Assert.Contains("C.Unused()", output);

        string text = File.ReadAllText(_filePath);

        Assert.DoesNotContain(UnusedMethod, text);
        Assert.Contains("static void Used() { }", text);
    }

    [Theory]
    [InlineData("symbol", "remove", "A.csproj", "--unused", "--dry-run")]
    [InlineData("symbol", "remove", "A.csproj", "--unused", "-d")]
    [InlineData("symbol", "find", "A.csproj", "--unused")]
    public async Task NoRemove_SymbolListedAndFileNotChanged(params string[] args)
    {
        (int exitCode, string output, string error) = await RunAsync(args);

        Assert.True(exitCode == 0, output + error);
        Assert.Contains("C.Unused()", output);
        Assert.Equal(Source, File.ReadAllText(_filePath));
    }

    [Theory]
    [InlineData("symbol", "find", "A.csproj", "--match", "symbol.Name == \"Used\"")]
    [InlineData("symbol", "find", "A.csproj", "--match-from", "match.cs")]
    public async Task Match_OnlyMatchingSymbolListed(params string[] args)
    {
        WriteMatchFile("Used");

        (int exitCode, string output, string error) = await RunAsync(args);

        Assert.True(exitCode == 0, output + error);
        Assert.Contains("C.Used()", output);
        Assert.Contains("1 symbol found", output);
        Assert.Equal(Source, File.ReadAllText(_filePath));
    }

    [Theory]
    [InlineData("--match-from", "match.cs")]
    [InlineData("--unused", "--match", "symbol.Name.EndsWith(\"sed\")")]
    public async Task Remove_Match_OnlyMatchingSymbolRemoved(params string[] args)
    {
        WriteMatchFile("Unused");

        (int exitCode, string output, string error) = await RunAsync(["symbol", "remove", "A.csproj", .. args]);

        Assert.True(exitCode == 0, output + error);

        string text = File.ReadAllText(_filePath);

        Assert.DoesNotContain(UnusedMethod, text);
        Assert.Contains("static void Main() { Used(); } static void Used() { }", text);
    }

    [Theory]
    [InlineData("It is not allowed to specify both 'match' and 'match-from'.", "--match", "true", "--match-from", "match.cs")]
    [InlineData("It is required to specify either 'match' or 'match-from'.", "--match", "")]
    [InlineData("(1,1): CS0103: ", "--match", "missing")]
    [InlineData("(1,1): CS0029: ", "--match", "symbol.Name")]
    [InlineData("Cannot find public method with signature 'Boolean M(ISymbol)'", "--match-from", "C.cs")]
    [InlineData("Could not find file '", "--match-from", "missing.cs")]
    public async Task InvalidMatch_Error(string expectedMessage, params string[] args)
    {
        WriteMatchFile("Unused");

        (int exitCode, string output, string error) = await RunAsync(["symbol", "remove", "A.csproj", .. args]);

        Assert.Equal(2, exitCode);
        Assert.Contains(expectedMessage, output + error);
        Assert.Equal(Source, File.ReadAllText(_filePath));
    }

    [Fact]
    public async Task DryRun_SolutionWithMultipleTargetFrameworks_ListsSameSymbolsAsRemove()
    {
        const string source = """
            static class C
            {
                private static void Unused() { Helper1(); }
                private static void Helper1() { Helper2(); }
                private static void Helper2() { }
            }
            """;

        File.WriteAllText(_filePath, source);

        File.WriteAllText(
            Path.Combine(_directoryPath, "A.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFrameworks>net9.0;net10.0</TargetFrameworks></PropertyGroup></Project>");

        File.WriteAllText(
            Path.Combine(_directoryPath, "A.slnx"),
            "<Solution><Project Path=\"A.csproj\" /></Solution>");

        string[] args = ["symbol", "remove", "A.slnx", "--unused", "--symbol-kind", "method"];

        (int exitCode, string dryRunOutput, string error) = await RunAsync([.. args, "--dry-run"]);

        Assert.True(exitCode == 0, dryRunOutput + error);
        Assert.Equal(source, File.ReadAllText(_filePath));

        (exitCode, string output, error) = await RunAsync(args);

        Assert.True(exitCode == 0, output + error);

        // The second project is analyzed after the symbol was removed from the first one.
        Assert.Contains("C.Helper1()", output);
        Assert.Equal(GetSymbols(output), GetSymbols(dryRunOutput));

        string text = File.ReadAllText(_filePath);

        Assert.DoesNotContain("Unused()", text);
        Assert.DoesNotContain("void Helper1()", text);

        static string[] GetSymbols(string output)
        {
            return output
                .Split('\n')
                .Select(f => f.Trim())
                .Where(f => f.StartsWith("method ", StringComparison.Ordinal))
                .ToArray();
        }
    }

    [Theory]
    [InlineData]
    [InlineData("--dry-run")]
    [InlineData("--ignore-generated-code")]
    public async Task Remove_NoFilter_Error(params string[] args)
    {
        (int exitCode, _, string error) = await RunAsync(["symbol", "remove", "A.csproj", .. args]);

        Assert.Equal(2, exitCode);
        Assert.StartsWith("At least one of these options is required to select symbols to be removed: '--unused', ", error);
        Assert.Equal(Source, File.ReadAllText(_filePath));
    }

    [Fact]
    public void EnsureFilterIsSpecified_NoFilter_Throws()
    {
        var options = new RemoveSymbolCommandLineOptions();

        Assert.Throws<UserErrorException>(() => options.EnsureFilterIsSpecified());

        // Command line parser sets missing options to an empty sequence.
        options.SymbolKind = Array.Empty<string>();
        options.Visibility = Array.Empty<string>();
        options.WithAttribute = Array.Empty<string>();
        options.WithoutAttribute = Array.Empty<string>();

        Assert.Throws<UserErrorException>(() => options.EnsureFilterIsSpecified());
    }

    [Fact]
    public void EnsureFilterIsSpecified_AnyFilter_DoesNotThrow()
    {
        string[] values = ["value"];

        new RemoveSymbolCommandLineOptions() { Unused = true }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { SymbolKind = values }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { Visibility = values }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { WithAttribute = values }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { WithoutAttribute = values }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { Match = "value" }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { MatchFrom = "value" }.EnsureFilterIsSpecified();
    }

    [Fact]
    public void Help_RemoveOptionIsHidden()
    {
        Command find = CommandLoader.LoadCommand(typeof(CommandGroups).Assembly, "symbol find");
        Command remove = CommandLoader.LoadCommand(typeof(CommandGroups).Assembly, "symbol remove");

        Assert.DoesNotContain("remove", find.Options.Select(f => f.Name));
        Assert.Contains("unused", find.Options.Select(f => f.Name));
        Assert.Contains("unused", remove.Options.Select(f => f.Name));
        Assert.Contains("dry-run", remove.Options.Select(f => f.Name));
        Assert.Null(remove.Alias);
    }

    private void WriteMatchFile(string symbolName)
    {
        // The file is in a project directory so it has to be excluded from compilation.
        File.WriteAllText(
            Path.Combine(_directoryPath, "match.cs"),
            $$"""
            using Microsoft.CodeAnalysis;

            public class Matcher
            {
                public bool IsMatch(ISymbol symbol) => symbol.Name == "{{symbolName}}";
            }
            """);

        File.WriteAllText(
            Path.Combine(_directoryPath, "Directory.Build.targets"),
            "<Project><ItemGroup><Compile Remove=\"match.cs\" /></ItemGroup></Project>");
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(params string[] args)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = _directoryPath,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        startInfo.ArgumentList.Add(typeof(CommandLineHelpers).Assembly.Location);

        foreach (string arg in args)
            startInfo.ArgumentList.Add(arg);

        using Process process = Process.Start(startInfo);

        process.StandardInput.Close();

        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();

        await Task.WhenAll(output, error);
        await process.WaitForExitAsync();

        return (process.ExitCode, await output, await error);
    }
}
