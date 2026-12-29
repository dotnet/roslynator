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
    [InlineData("symbol find a.sln --unused", "symbol find|a.sln|--unused")]
    [InlineData("symbol list a.sln", "symbol list|a.sln")]
    [InlineData("symbol remove a.sln --unused", "symbol remove|a.sln|--unused")]
    [InlineData("symbol rename a.sln", "symbol rename|a.sln")]
    [InlineData("symbol help", "symbol|help")]
    [InlineData("find-symbol a.sln --unused", "symbol find|a.sln|--unused")]
    [InlineData("list-symbols a.sln", "symbol list|a.sln")]
    [InlineData("rename-symbol --help", "symbol rename|--help")]
    [InlineData("help rename-symbol", "help|symbol rename")]
    [InlineData("analyze find-symbol", "analyze|find-symbol")]
    public static void ResolveCommandName(string args, string expected)
    {
        Assert.Equal(expected.Split('|'), CommandGroups.ResolveCommandName(args.Split(' ')));
    }

    [Theory]
    [InlineData("rules", true)]
    [InlineData("rules --help", true)]
    [InlineData("help rules", true)]
    [InlineData("symbol", true)]
    [InlineData("symbol help", true)]
    [InlineData("symbol --help", true)]
    [InlineData("help symbol", true)]
    [InlineData("symbol find", false)]
    [InlineData("symbol remove", false)]
    [InlineData("find-symbol", false)]
    [InlineData("rules audit", false)]
    [InlineData("help rules audit", false)]
    [InlineData("analyze rules", false)]
    public static void TryGetGroupWithoutCommand(string args, bool expected)
    {
        Assert.Equal(expected, CommandGroups.TryGetGroupWithoutCommand(CommandGroups.ResolveCommandName(args.Split(' ')), out _));
    }
}
