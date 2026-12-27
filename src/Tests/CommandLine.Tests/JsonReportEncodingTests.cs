// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using Roslynator.CommandLine.Json;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class JsonReportEncodingTests
{
    [Fact]
    public static void GitLab_NoByteOrderMark()
    {
        byte[] bytes = WriteReport(path => DiagnosticGitLabJsonSerializer.Serialize([], path));

        Assert.Equal((byte)'[', bytes[0]);
    }

    [Fact]
    public static void Sarif_NoByteOrderMark()
    {
        byte[] bytes = WriteReport(path => DiagnosticSarifJsonSerializer.Serialize([], path));

        Assert.Equal((byte)'{', bytes[0]);
    }

    private static byte[] WriteReport(Action<string> write)
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            write(path);

            return File.ReadAllBytes(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
