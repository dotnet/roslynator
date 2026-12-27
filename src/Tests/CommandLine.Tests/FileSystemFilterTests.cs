// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FileSystemFilterTests
{
    private static readonly string _basePath = Path.Combine(Path.GetTempPath(), "FileSystemFilterTests");

    [Theory]
    // only exclude
    [InlineData(null, "**/Two.cs", "src/A/C1.cs", true)]
    [InlineData(null, "**/Two.cs", "src/A/Two.cs", false)]
    [InlineData(null, "**/A/**", "src/A/C1.cs", false)]
    [InlineData(null, "**/A", "src/A/C1.cs", false)]
    [InlineData(null, "../src/A/Two.cs", "src/A/C1.cs", true)]
    [InlineData(null, "../src/A/Two.cs", "src/A/Two.cs", false)]
    [InlineData(null, "../src/A", "src/A/Two.cs", false)]
    [InlineData(null, @"..\src\**", "src/A/Two.cs", false)]
    [InlineData(null, "../**/Two.cs", "src/A/Two.cs", false)]
    [InlineData(null, "../shared/**", "src/A/Two.cs", true)]
    // pattern without leading '**' or '../' is relative to the root directory
    [InlineData(null, "src/**", "src/A/Two.cs", true)]
    [InlineData(null, "*", "src/A/Two.cs", true)]
    [InlineData(null, "Two.cs", "src/A/Two.cs", true)]
    // directory whose name starts with the name of the root directory
    [InlineData(null, "**/Two.cs", "build2/C1.cs", true)]
    [InlineData(null, "**/Two.cs", "build2/Two.cs", false)]
    // only include
    [InlineData("**", null, "src/A/C1.cs", true)]
    [InlineData("**/Two.cs", null, "src/A/Two.cs", true)]
    [InlineData("**/Two.cs", null, "src/A/C1.cs", false)]
    [InlineData("../src/**", null, "src/A/C1.cs", true)]
    [InlineData("../src/**", null, "shared/S.cs", false)]
    [InlineData("src/**", null, "src/A/C1.cs", false)]
    [InlineData("Two.cs", null, "src/A/Two.cs", false)]
    // include and exclude
    [InlineData("../src/**", "**/Two.cs", "src/A/C1.cs", true)]
    [InlineData("../src/**", "**/Two.cs", "src/A/Two.cs", false)]
    [InlineData("**/*.cs", "../src/**", "shared/S.cs", true)]
    [InlineData("**/*.cs", "../src/**", "src/A/C1.cs", false)]
    public static void FileOutsideRoot(string include, string exclude, string filePath, bool expected)
    {
        Verify("build", include, exclude, filePath, expected);
    }

    [Theory]
    [InlineData(null, "**/Two.cs", true)]
    [InlineData(null, "**/S.cs", false)]
    [InlineData(null, "../../shared/S.cs", false)]
    [InlineData(null, "../shared/S.cs", true)]
    [InlineData(null, "../../**/S.cs", false)]
    [InlineData("**/S.cs", null, true)]
    [InlineData("../../shared/**", null, true)]
    [InlineData("../**", null, false)]
    public static void LinkedFile(string include, string exclude, bool expected)
    {
        Verify("src/A", include, exclude, "shared/S.cs", expected);
    }

    [Theory]
    [InlineData(null, "**/Two.cs", "A/C1.cs", true)]
    [InlineData(null, "**/Two.cs", "A/Two.cs", false)]
    [InlineData(null, "A/Two.cs", "A/Two.cs", false)]
    [InlineData(null, "A", "A/Two.cs", false)]
    [InlineData(null, "Two.cs", "A/Two.cs", true)]
    [InlineData(null, "../src/**", "A/Two.cs", true)]
    [InlineData("A/**", null, "A/Two.cs", true)]
    [InlineData("A", null, "A/Two.cs", false)]
    [InlineData("../src/**", null, "A/Two.cs", false)]
    [InlineData("A/**", "**/Two.cs", "A/Two.cs", false)]
    public static void FileInsideRoot(string include, string exclude, string filePath, bool expected)
    {
        Verify("src", include, exclude, "src/" + filePath, expected);
    }

    [Fact]
    public static void ParentDirectoryOfRootDoesNotAffectMatch()
    {
        // the name of a directory that contains both the root directory and the file is not matched
        Verify("build", include: null, exclude: "**/FileSystemFilterTests/**", "src/A/C1.cs", expected: true);
    }

    [WindowsTheory]
    [InlineData(null, "**/Two.cs", @"D:\src\C1.cs", true)]
    [InlineData(null, "**/Two.cs", @"D:\src\Two.cs", false)]
    [InlineData("**/Two.cs", null, @"D:\src\Two.cs", true)]
    [InlineData("../**", null, @"D:\src\Two.cs", false)]
    [InlineData(null, "**/Two.cs", @"c:\REPO\src\Two.cs", false)]
    [InlineData(null, "../src/**", @"c:\REPO\src\Two.cs", false)]
    public static void Windows(string include, string exclude, string filePath, bool expected)
    {
        Assert.Equal(expected, CreateFilter(@"C:\repo\build", include, exclude).IsMatch(filePath));
    }

    [Fact]
    public static void Symbol()
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "A",
            [
                CSharpSyntaxTree.ParseText("partial class C { }", path: Path.Combine(_basePath, "src/A/C1.cs")),
                CSharpSyntaxTree.ParseText("partial class C { } class Two { }", path: Path.Combine(_basePath, "src/A/Two.cs")),
                CSharpSyntaxTree.ParseText("class Three { }", path: Path.Combine(_basePath, "src/A/Three.cs")),
            ]);

        FileSystemFilter filter = CreateFilter(Path.Combine(_basePath, "build"), include: null, exclude: "**/Two.cs");

        Assert.False(filter.IsMatch(compilation.GetTypeByMetadataName("C")));
        Assert.False(filter.IsMatch(compilation.GetTypeByMetadataName("Two")));
        Assert.True(filter.IsMatch(compilation.GetTypeByMetadataName("Three")));
    }

    private static void Verify(string rootDirectoryPath, string include, string exclude, string filePath, bool expected)
    {
        FileSystemFilter filter = CreateFilter(Path.Combine(_basePath, rootDirectoryPath), include, exclude);

        Assert.Equal(expected, filter.IsMatch(Path.Combine(_basePath, filePath)));
    }

    private static FileSystemFilter CreateFilter(string rootDirectoryPath, string include, string exclude)
    {
        FileSystemFilter filter = FileSystemFilter.CreateOrDefault(
            (include is not null) ? [include] : [],
            (exclude is not null) ? [exclude] : []);

        filter.RootDirectoryPath = rootDirectoryPath;

        return filter;
    }

    private sealed class WindowsTheoryAttribute : TheoryAttribute
    {
        public WindowsTheoryAttribute()
        {
            if (!OperatingSystem.IsWindows())
                Skip = "Windows only";
        }
    }
}
