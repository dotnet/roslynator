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
        Assert.Throws<UserErrorException>(() => new RemoveSymbolCommandLineOptions().EnsureFilterIsSpecified());

        // Command line parser sets missing options to an empty sequence.
        Assert.Throws<UserErrorException>(() => new RemoveSymbolCommandLineOptions()
        {
            SymbolKind = [],
            Visibility = [],
            WithAttribute = [],
            WithoutAttribute = [],
        }.EnsureFilterIsSpecified());
    }

    [Fact]
    public void EnsureFilterIsSpecified_AnyFilter_DoesNotThrow()
    {
        new RemoveSymbolCommandLineOptions() { Unused = true }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { SymbolKind = ["class"] }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { Visibility = ["private"] }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { WithAttribute = ["System.ObsoleteAttribute"] }.EnsureFilterIsSpecified();
        new RemoveSymbolCommandLineOptions() { WithoutAttribute = ["System.ObsoleteAttribute"] }.EnsureFilterIsSpecified();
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
