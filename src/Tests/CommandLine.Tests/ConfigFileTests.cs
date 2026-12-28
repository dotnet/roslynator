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

            UserErrorException exception = Assert.Throws<UserErrorException>(() => ConfigFile.Update(path, [ConfigFileEdit.RemoveLine(path, 1)], original: null));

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
            ConfigFile.Parse("", text).ApplyEdits([ConfigFileEdit.AddSeverity("", "*.cs", "RCS0052", "suggestion")]));
    }

    [Fact]
    public static void ApplyEdits_NoSeverityInSection_NoNewLineAtEndOfFile()
    {
        const string text = "[*.vb]\ndotnet_diagnostic.RCS0001.severity = none\n[*.cs]\no = x";

        // Rule required by more options is enabled only once.
        Assert.Equal(
            text + "\ndotnet_diagnostic.RCS1016.severity = suggestion",
            ConfigFile.Parse("", text).ApplyEdits([ConfigFileEdit.AddSeverity("", "*.cs", "RCS1016", "suggestion"), ConfigFileEdit.AddSeverity("", "*.cs", "RCS1016", "suggestion")]));
    }

    [Fact]
    public static void ApplyEdits_SetValue_PreservesRestOfLine()
    {
        Assert.Equal(
            "[*.cs]\r\n  a.b : none  # comment\r\nc = d",
            ConfigFile.Parse("", "[*.cs]\r\n  a.b : x  # comment\r\nc = d").ApplyEdits([ConfigFileEdit.SetValue("", 1, "none")]));
    }

    [Theory]
    [InlineData("", "[*.cs]\nroslynator_o = x\ndotnet_diagnostic.RCS0001.severity = none\n")]
    [InlineData("[*]\na = b", "[*]\na = b\n\n[*.cs]\nroslynator_o = x\ndotnet_diagnostic.RCS0001.severity = none\n")]
    [InlineData(
        "root = true\n\n# comment\n[a/*.cs]\ndotnet_diagnostic.RCS1001.severity = none\n",
        "root = true\n\n[*.cs]\nroslynator_o = x\ndotnet_diagnostic.RCS0001.severity = none\n\n# comment\n[a/*.cs]\ndotnet_diagnostic.RCS1001.severity = none\n")]
    [InlineData("[*.cs]\n\n[*.vb]\na = b\n", "[*.cs]\nroslynator_o = x\ndotnet_diagnostic.RCS0001.severity = none\n\n[*.vb]\na = b\n")]
    public static void ApplyEdits_SectionWithoutEntries(string text, string expected)
    {
        ConfigFileEdit[] edits = [ConfigFileEdit.AddSeverity("", "*.cs", "RCS0001", "none"), ConfigFileEdit.AddEntry("", "*.cs", "roslynator_o", "x")];

        Assert.Equal(expected, ConfigFile.Parse("", text).ApplyEdits(edits).Replace("\r\n", "\n"));
    }

    [Fact]
    public static void ApplyEdits_CommentIsNotSeparatedFromEntry()
    {
        const string text = "[*.cs]\na = b\n# comment\ndotnet_diagnostic.RCS1001.severity = none\n";

        Assert.Equal(
            text.Replace("# comment", "dotnet_diagnostic.RCS0001.severity = none\n# comment"),
            ConfigFile.Parse("", text).ApplyEdits([ConfigFileEdit.AddSeverity("", "*.cs", "RCS0001", "none")]));
    }

    [Theory]
    [InlineData("error", true)]
    [InlineData("3", false)]
    [InlineData("", false)]
    public static void ParseSeverity(string value, bool expected)
    {
        Assert.Equal(expected, ParseHelpers.TryParseOptionValueAsEnum(value, "severity", out RuleSeverity _));
    }

    [Fact]
    public static void Update_FileDoesNotExist_FileIsCreated()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            ConfigFile.Update(path, [ConfigFileEdit.AddSeverity(path, "*.cs", "RCS0001", "none")], original: null);

            Assert.Equal<string>(["[*.cs]", "dotnet_diagnostic.RCS0001.severity = none"], File.ReadAllLines(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("[*.cs]\na = b\n")]
    [InlineData(null)]
    public static void Update_FileWasChanged_FileIsNotUpdated(string original)
    {
        const string text = "[*.cs]\nx = y\na = b\n";
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, text);
            ConfigFile originalFile = (original is not null) ? ConfigFile.Parse(path, original) : null;

            Assert.Throws<UserErrorException>(() => ConfigFile.VerifyNotChanged(path, originalFile));
            Assert.Throws<UserErrorException>(() => ConfigFile.Update(path, [ConfigFileEdit.RemoveLine(path, 1)], originalFile));
            Assert.Equal(text, File.ReadAllText(path));

            ConfigFile.VerifyNotChanged(path, ConfigFile.Parse(path, text));
        }
        finally
        {
            File.Delete(path);
        }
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

            // Roslyn can decode the file with a different encoding
            ConfigFile.Update(path, [ConfigFileEdit.RemoveLine(path, 1)], ConfigFile.Parse(path, "# \uFFFD\r\na = b\r\n"));

            byte[] expected = [.. preamble, .. rest];

            Assert.Equal(expected, File.ReadAllBytes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
