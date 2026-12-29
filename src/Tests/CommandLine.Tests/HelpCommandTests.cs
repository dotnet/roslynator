// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class HelpCommandTests
{
    [Fact]
    public static void LoadCommands_HiddenCommandIsNotListed()
    {
        Assert.DoesNotContain(HelpCommand.LoadCommands(), f => f.Name == "migrate");
        Assert.Contains(HelpCommand.LoadCommands(), f => f.Name == "analyze");
    }

    [Fact]
    public static void LoadCommand_HiddenCommandIsFound()
    {
        Command command = CommandLoader.LoadCommand(typeof(HelpCommand).Assembly, "migrate");

        Assert.NotNull(command);
        Assert.True(command.Hidden);
    }
}
