// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using Xunit;

namespace Roslynator.CommandLine.Tests;

public static class CommandGroupsTests
{
    [Theory]
    [InlineData("rules audit a.sln --fix", "rules audit|a.sln|--fix")]
    [InlineData("rules configure a.sln --mode all", "rules configure|a.sln|--mode|all")]
    [InlineData("help rules audit", "help|rules audit")]
    [InlineData("rules", "rules")]
    [InlineData("rules --help", "rules|--help")]
    [InlineData("analyze rules audit", "analyze|rules|audit")]
    [InlineData("help", "help")]
    public static void JoinCommandName(string args, string expected)
    {
        Assert.Equal(expected.Split('|'), CommandGroups.JoinCommandName(args.Split(' ')));
    }

    [Theory]
    [InlineData("rules", true)]
    [InlineData("rules --help", true)]
    [InlineData("help rules", true)]
    [InlineData("rules audit", false)]
    [InlineData("help rules audit", false)]
    [InlineData("analyze rules", false)]
    public static void TryGetGroupWithoutCommand(string args, bool expected)
    {
        Assert.Equal(expected, CommandGroups.TryGetGroupWithoutCommand(CommandGroups.JoinCommandName(args.Split(' ')), out _));
    }
}
