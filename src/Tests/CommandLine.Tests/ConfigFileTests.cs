// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.IO;
using System.Text;
using Roslynator.CommandLine.Rules;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class ConfigFileTests
{
    [Fact]
    public static void Update_ReadOnlyFile_ThrowsUserError()
    {
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, "[*.cs]\na = b\n");
            File.SetAttributes(path, FileAttributes.ReadOnly);

            UserErrorException exception = Assert.Throws<UserErrorException>(() => ConfigFile.Update(path, [new ConfigFileEdit(path, 1)]));

            Assert.Contains(path, exception.Message);
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
    }

    [Fact]
    public static void Parse_ReadsEntries()
    {
        var file = ConfigFile.Parse(
            "/.editorconfig",
            "root = true\n# a = b\n[*.cs]\n  Dotnet_Diagnostic.rcs1001.Severity : none # comment\nroslynator_use_var=always\n");

        Assert.Equal<ConfigEntry>(
            [
                new ConfigEntry(0, "", "root", "true", null),
                new ConfigEntry(3, "*.cs", "dotnet_diagnostic.rcs1001.severity", "none", "RCS1001"),
                new ConfigEntry(4, "*.cs", "roslynator_use_var", "always", null),
            ],
            file.Entries);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public static void ApplyEdits_KeepsSeveritiesSorted(string newLine)
    {
        string text = string.Join(newLine, "[*.cs]", "o = x", "", "dotnet_diagnostic.RCS0001.severity = none", "dotnet_diagnostic.RCS1001.severity = none", "");

        Assert.Equal(
            string.Join(newLine, "[*.cs]", "o = x", "", "dotnet_diagnostic.RCS0001.severity = none", "dotnet_diagnostic.RCS0052.severity = suggestion", "dotnet_diagnostic.RCS1001.severity = none", ""),
            ConfigFile.Parse("", text).ApplyEdits([new ConfigFileEdit("", 1, "RCS0052")]));
    }

    [Fact]
    public static void ApplyEdits_NoSeverityInSection_NoNewLineAtEndOfFile()
    {
        const string text = "[*.vb]\ndotnet_diagnostic.RCS0001.severity = none\n[*.cs]\no = x";

        // Rule required by more options is enabled only once.
        Assert.Equal(
            text + "\ndotnet_diagnostic.RCS1016.severity = suggestion",
            ConfigFile.Parse("", text).ApplyEdits([new ConfigFileEdit("", 3, "RCS1016"), new ConfigFileEdit("", 3, "RCS1016")]));
    }

    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF }, new byte[] { 0xC3, 0xA1 })]
    [InlineData(new byte[0], new byte[] { 0xC3, 0xA1 })]
    [InlineData(new byte[0], new byte[] { 0xE1 })]
    public static void Update_PreservesEncoding(byte[] preamble, byte[] nonAscii)
    {
        string path = Path.GetTempFileName();

        try
        {
            byte[] rest = [.. Encoding.ASCII.GetBytes("# "), .. nonAscii, .. Encoding.ASCII.GetBytes("\r\n")];

            File.WriteAllBytes(path, [.. preamble, .. rest, .. Encoding.ASCII.GetBytes("a = b\r\n")]);

            ConfigFile.Update(path, [new ConfigFileEdit(path, 1)]);

            byte[] expected = [.. preamble, .. rest];

            Assert.Equal(expected, File.ReadAllBytes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
