// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Roslynator.CommandLine;

/// <summary>
/// Adds support for nested commands (such as 'rules audit') which are not supported by the command line parser.
/// The nested command is a verb whose name contains a space, so its two arguments have to be joined before they are parsed.
/// </summary>
internal static class CommandGroups
{
    public const string Rules = "rules";

    public const string Symbol = "symbol";

    private static readonly Command[] _commands = CommandLoader.LoadCommands(typeof(CommandGroups).Assembly).ToArray();

    private static readonly HashSet<string> _names = _commands
        .Where(f => f.Name.Contains(' '))
        .Select(f => f.Name.Substring(0, f.Name.IndexOf(' ')))
        .ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<string, string> _aliases = _commands
        .Where(f => f.Alias is not null)
        .ToDictionary(f => f.Alias, f => f.Name, StringComparer.Ordinal);

    /// <summary>
    /// Replaces an alias with the name of the command and joins name of the group with name of its command.
    /// </summary>
    public static string[] ResolveCommandName(string[] args)
    {
        int index = GetCommandIndex(args);

        if (index < args.Length
            && _aliases.TryGetValue(args[index], out string commandName))
        {
            return args
                .Take(index)
                .Append(commandName)
                .Concat(args.Skip(index + 1))
                .ToArray();
        }

        if (!IsGroup(args, index)
            || index + 1 >= args.Length
            || args[index + 1] == "help"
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
