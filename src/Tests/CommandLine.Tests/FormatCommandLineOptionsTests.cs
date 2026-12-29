// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class FormatCommandLineOptionsTests
{
    [Fact]
    public static void Culture_IsNotDisplayedInHelp()
    {
        Command command = CommandLoader.LoadCommand(typeof(FormatCommandLineOptions).Assembly, "format");

        Assert.DoesNotContain(command.Options, f => f.Name == "culture");
        Assert.Contains(command.Options, f => f.Name == "include-generated-code");
    }
}
