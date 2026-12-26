// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Roslynator.CommandLine;

internal class ConsoleDialog : IUserDialog
{
    private readonly CancellationToken _cancellationToken;

    public ConsoleDialog(ConsoleDialogDefinition definition, string indent, CancellationToken cancellationToken = default)
    {
        _cancellationToken = cancellationToken;
        Definition = definition;
        Indent = indent;
    }

    public ConsoleDialogDefinition Definition { get; }

    public string Indent { get; }

    public DialogResult ShowDialog(string text)
    {
        while (true)
        {
            Console.Write($"{Indent}{text} ({Definition.ShortHelp}): ");

            string s = ReadLine()?.Trim();

            if (s is not null)
            {
                if (s.Length == 0)
                    return DialogResult.None;

                if (Definition.TryGetValue(s, out DialogResult dialogResult))
                {
                    if (dialogResult == DialogResult.Cancel)
                        throw new OperationCanceledException();

                    return dialogResult;
                }
            }
            else
            {
                Console.WriteLine();
                return DialogResult.None;
            }

            Console.WriteLine($"{Indent}Value '{s}' is invalid. Allowed values are: {Definition.LongHelp}");
        }
    }

    private string ReadLine()
    {
        // Console.ReadLine keeps waiting after ctrl+c when the event Console.CancelKeyPress is canceled.
        Task<string> task = Task.Run(() => Console.ReadLine());

        task.Wait(_cancellationToken);

        return task.Result;
    }
}
