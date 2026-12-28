// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;

namespace Roslynator.CommandLine;

internal static class CommandLineHelpers
{
    public static bool IsGlobPatternForFileOrFolder(string pattern)
    {
        return !IsGlobPatternForProject(pattern)
            && !IsGlobPatternForSolution(pattern);
    }

    public static bool IsGlobPatternForProject(string pattern)
    {
        return pattern.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || pattern.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsGlobPatternForSolution(string pattern)
    {
        return pattern.EndsWith(".sln", StringComparison.OrdinalIgnoreCase)
            || pattern.EndsWith(".slnf", StringComparison.OrdinalIgnoreCase)
            || pattern.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureOutputDirectoryExists(string filePath)
    {
        string directoryPath;
        try
        {
            string fullPath = Path.GetFullPath(filePath);

            if (Directory.Exists(fullPath)
                || Path.GetFileName(fullPath).Length == 0)
            {
                throw new UserErrorException($"Path to an output file is required but '{filePath}' is a directory.");
            }

            directoryPath = Path.GetDirectoryName(fullPath);
        }
        catch (Exception ex) when (ex is ArgumentException
            || ex is NotSupportedException
            || ex is PathTooLongException)
        {
            throw new UserErrorException($"Path to an output file '{filePath}' is invalid: {ex.Message}", ex);
        }

        try
        {
            Directory.CreateDirectory(directoryPath);
        }
        catch (Exception ex) when (ex is IOException
            || ex is UnauthorizedAccessException)
        {
            throw new UserErrorException($"Cannot create directory '{directoryPath}' for an output file: {ex.Message}", ex);
        }
    }

    public static void WaitForKeyPress(string message = null)
    {
        if (Console.IsInputRedirected)
            return;

        Console.Write(message ?? "Press any key to continue...");
        Console.ReadKey();
        Console.WriteLine();
    }
}
