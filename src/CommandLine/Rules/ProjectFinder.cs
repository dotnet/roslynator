// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Finds projects on a disk, including those that are not part of a solution.
/// </summary>
internal static class ProjectFinder
{
    /// <summary>
    /// Gets paths to C# and VB projects that a config file can be applied to.
    /// </summary>
    public static IEnumerable<string> FindProjects(string configFilePath)
    {
        string rootDirectoryPath = Path.GetDirectoryName(configFilePath);

        // '.globalconfig' is applied regardless of 'root = true' in other files.
        bool isEditorConfig = string.Equals(Path.GetFileName(configFilePath), ".editorconfig", StringComparison.OrdinalIgnoreCase);

        var directories = new Stack<string>();
        directories.Push(rootDirectoryPath);

        while (directories.Count > 0)
        {
            string directoryPath = directories.Pop();

            foreach (string path in GetEntries(directoryPath, f => Directory.GetFiles(f)).Where(f => IsProjectFile(f)))
                yield return path;

            foreach (string path in GetEntries(directoryPath, f => Directory.GetDirectories(f)))
            {
                if (!IsIgnored(path)
                    && !(isEditorConfig && IsRoot(path)))
                {
                    directories.Push(path);
                }
            }
        }
    }

    private static bool IsProjectFile(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() is ".csproj" or ".vbproj";
    }

    // Hidden directories, build outputs, links and other repositories (for example submodules)
    private static bool IsIgnored(string directoryPath)
    {
        string name = Path.GetFileName(directoryPath);
        string gitPath = Path.Combine(directoryPath, ".git");

        return name[0] == '.'
            || name.ToLowerInvariant() is "bin" or "obj" or "node_modules"
            || (new DirectoryInfo(directoryPath).Attributes & FileAttributes.ReparsePoint) != 0
            || Directory.Exists(gitPath)
            || File.Exists(gitPath);
    }

    private static bool IsRoot(string directoryPath)
    {
        string path = Path.Combine(directoryPath, ".editorconfig");

        try
        {
            return File.Exists(path)
                && ConfigFile.Parse(path, File.ReadAllText(path)).IsRoot;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string[] GetEntries(string directoryPath, Func<string, string[]> getEntries)
    {
        try
        {
            return getEntries(directoryPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }
}
