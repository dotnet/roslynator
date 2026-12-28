// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class UserErrorTests : IDisposable
{
    private readonly string _directoryPath = Path.Combine(Path.GetTempPath(), "roslynator-" + Guid.NewGuid().ToString("N"));

    public UserErrorTests()
    {
        Directory.CreateDirectory(_directoryPath);

        File.WriteAllText(
            Path.Combine(_directoryPath, "A.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        Directory.CreateDirectory(Path.Combine(_directoryPath, "directory"));
    }

    public void Dispose()
    {
        Directory.Delete(_directoryPath, recursive: true);
    }

    [Theory]
    [InlineData("Project or solution file not found: '", "analyze", "missing.csproj")]
    [InlineData("Path to a project or solution file is required but '", "analyze", "directory")]
    [InlineData("Path to an output file is required but 'directory' is a directory.", "analyze", "A.csproj", "--output", "directory")]
    [InlineData("Cannot create directory '", "analyze", "A.csproj", "--output", "A.csproj/report.xml")]
    [InlineData("MSBuild directory not found: 'missing'.", "analyze", "A.csproj", "--msbuild-path", "missing")]
    [InlineData("It is not allowed to specify both '--supported-diagnostics' and '--ignored-diagnostics'.", "analyze", "A.csproj", "--supported-diagnostics", "CS0168", "--ignored-diagnostics", "CS0169")]
    [InlineData("It is not allowed to specify both '--supported-diagnostics' and '--ignored-diagnostics'.", "fix", "A.csproj", "--supported-diagnostics", "CS0168", "--ignored-diagnostics", "CS0169")]
    [InlineData("Command 'missing' does not exist.", "help", "missing")]
    [InlineData("Cannot create log file 'missing/file.log': ", "analyze", "A.csproj", "--file-log", "missing/file.log")]
    [InlineData("Could not find file '", "rename-symbol", "A.csproj", "--match-from", "missing.cs", "--new-name", "x")]
    public async Task UserError_WritesOnlyMessage(string expectedMessage, params string[] args)
    {
        (int exitCode, string error) = await RunAsync(args);

        Assert.Equal(2, exitCode);
        Assert.StartsWith(expectedMessage, error);
        Assert.DoesNotContain(Environment.NewLine, error.TrimEnd());
    }

    [Fact]
    public async Task UserError_DiagnosticVerbosity_WritesStackTrace()
    {
        (int exitCode, string error) = await RunAsync("analyze", "missing.csproj", "--verbosity", "diagnostic");

        Assert.Equal(2, exitCode);
        Assert.Contains("Project or solution file not found: '", error);
        Assert.Contains("   at Roslynator.CommandLine.", error);
    }

    [Fact]
    public async Task UserError_IsWrittenToFileLog()
    {
        (int exitCode, string error) = await RunAsync("analyze", "missing.csproj", "--file-log", "file.log");

        Assert.Equal(2, exitCode);
        Assert.Equal(error.TrimEnd(), File.ReadAllText(Path.Combine(_directoryPath, "file.log")).TrimEnd());
    }

    [Fact]
    public void EnsureOutputDirectoryExists_CreatesDirectory()
    {
        string directoryPath = Path.Combine(_directoryPath, "a", "b");

        CommandLineHelpers.EnsureOutputDirectoryExists(Path.Combine(directoryPath, "report.xml"));

        Assert.True(Directory.Exists(directoryPath));
    }

    private async Task<(int ExitCode, string Error)> RunAsync(params string[] args)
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

        return (process.ExitCode, await error);
    }
}
