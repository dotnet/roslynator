// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Linq;

namespace Roslynator.CommandLine;

/// <summary>
/// Adds support for nested commands (such as 'rules audit') which are not supported by the command line parser.
/// The nested command is a verb whose name contains a space, so its two arguments have to be joined before they are parsed.
/// </summary>
internal static class CommandGroups
{
    public const string Rules = "rules";

    private static readonly string[] _names = [Rules];

    public static string[] JoinCommandName(string[] args)
    {
        int index = GetCommandIndex(args);

        if (!IsGroup(args, index)
            || index + 1 >= args.Length
            || args[index + 1].FirstOrDefault() == '-')
        {
            return args;
        }

        return args
            .Take(index)
            .Append($"{args[index]} {args[index + 1]}")
            .Concat(args.Skip(index + 2))
            .ToArray();
    }

    /// <summary>
    /// Gets name of the group if arguments contain only the group and not its command.
    /// </summary>
    public static bool TryGetGroupWithoutCommand(string[] args, out string name)
    {
        int index = GetCommandIndex(args);

        name = (IsGroup(args, index)) ? args[index] : null;

        return name is not null;
    }

    private static int GetCommandIndex(string[] args)
    {
        return (args.Length > 0 && args[0] == "help") ? 1 : 0;
    }

    private static bool IsGroup(string[] args, int index)
    {
        return index < args.Length
            && _names.Contains(args[index]);
    }
}
