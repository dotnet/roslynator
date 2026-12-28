// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Roslynator.CommandLine;

/// <summary>
/// Finds out whether projects were loaded properly.
/// </summary>
internal static class ProjectLoadChecker
{
    private const string AssetsFileName = "project.assets.json";

    private const int MaxProjectNames = 10;

    private static readonly Regex _projectExtensionRegex = new(@"\.\w*proj\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Gets messages that should be displayed to the user. Messages that are common for healthy projects are left out.
    /// </summary>
    /// <param name="diagnostics">All diagnostics of the workspace. They are not cleared when another project or solution is opened.</param>
    /// <param name="projects">Projects that are currently loaded.</param>
    /// <param name="processedMessages">Messages that were already processed (displayed or left out). New messages are added to it.</param>
    public static ImmutableArray<string> GetLoadFailures(
        IEnumerable<WorkspaceDiagnostic> diagnostics,
        IEnumerable<Project> projects,
        HashSet<string> processedMessages)
    {
        Dictionary<string, Project> projectsByPath = GetProjectsByPath(projects);
        var packageWarnings = new Dictionary<string, ImmutableArray<string>>();

        return diagnostics
            .Where(f => f.Kind == WorkspaceDiagnosticKind.Failure)
            .Select(f => f.Message)
            // Each message is processed once, when its project is loaded. It is also reported for each target framework.
            .Where(f => processedMessages.Add(f) && !IsUnsupportedProjectType(f) && !IsPackageWarning(f))
            .ToImmutableArray();

        // Workspace reports warnings from NuGet (for example a vulnerable package) as failures, even though the project is loaded properly.
        bool IsPackageWarning(string message)
        {
            foreach (KeyValuePair<string, Project> kvp in projectsByPath)
            {
                if (!message.Contains(kvp.Key))
                    continue;

                if (!packageWarnings.TryGetValue(kvp.Key, out ImmutableArray<string> warnings))
                {
                    warnings = GetPackageWarnings(kvp.Value);
                    packageWarnings[kvp.Key] = warnings;
                }

                if (warnings.Any(f => message.Contains(f)))
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Gets a message that lists projects that are not restored, or <c>null</c> if there are none.
    /// </summary>
    public static string GetNotRestoredMessage(IEnumerable<Project> projects)
    {
        List<string> names = GetProjectsByPath(projects)
            .Where(f => IsNotRestored(f.Value))
            .Select(f => Path.GetFileNameWithoutExtension(f.Key))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        if (names.Count == 0)
            return null;

        string list = string.Join(", ", names.Take(MaxProjectNames));

        if (names.Count > MaxProjectNames)
            list += $" and {names.Count - MaxProjectNames} more";

        return $"NuGet packages are not restored, analyzers and references may be missing. Run 'dotnet restore'. Projects: {list}";
    }

    /// <summary>
    /// Determines whether the project is loaded and its packages are restored, so all its analyzers are known.
    /// </summary>
    public static bool IsLoadedAndRestored(Project project)
    {
        return !string.IsNullOrEmpty(project.CompilationOutputInfo.AssemblyPath)
            && !IsNotRestored(project);
    }

    private static Dictionary<string, Project> GetProjectsByPath(IEnumerable<Project> projects)
    {
        // Project with multiple target frameworks is loaded as multiple projects with the same path.
        return projects
            .Where(f => f.FilePath is not null)
            .GroupBy(f => f.FilePath)
            .ToDictionary(f => f.Key, f => f.First());
    }

    // The text of the message may be localized so only file extensions are checked.
    private static bool IsUnsupportedProjectType(string message)
    {
        MatchCollection matches = _projectExtensionRegex.Matches(message);

        return matches.Count > 0
            && matches.Cast<Match>().All(f => f.Value.ToLowerInvariant() is not (".csproj" or ".vbproj" or ".fsproj"));
    }

    private static bool IsNotRestored(Project project)
    {
        // Path is not available if the project was not loaded, which is reported separately.
        return !string.IsNullOrEmpty(project.CompilationOutputInfo.AssemblyPath)
            && FindAssetsFile(project) is null
            && IsSdkStyleProject(project.FilePath);
    }

    private static string FindAssetsFile(Project project)
    {
        // Path to the assembly in the intermediate directory, for example 'obj/Debug/net10.0/A.dll' or 'artifacts/obj/A/debug/A.dll'.
        string directoryPath = Path.GetDirectoryName(project.CompilationOutputInfo.AssemblyPath);

        while (!string.IsNullOrEmpty(directoryPath))
        {
            string path = Path.Combine(directoryPath, AssetsFileName);

            if (File.Exists(path))
                return path;

            directoryPath = Path.GetDirectoryName(directoryPath);
        }

        string defaultPath = Path.Combine(Path.GetDirectoryName(project.FilePath), "obj", AssetsFileName);

        return (File.Exists(defaultPath)) ? defaultPath : null;
    }

    // Other projects do not have to use NuGet, or they may use 'packages.config'.
    private static bool IsSdkStyleProject(string path)
    {
        try
        {
            XElement root = XDocument.Load(path).Root;

            return root.Attribute("Sdk") is not null
                || root.Elements().Any(f => f.Name.LocalName == "Sdk"
                    || (f.Name.LocalName == "Import" && f.Attribute("Sdk") is not null));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
        {
            return false;
        }
    }

    private static ImmutableArray<string> GetPackageWarnings(Project project)
    {
        string path = FindAssetsFile(project);

        if (path is null)
            return ImmutableArray<string>.Empty;

        try
        {
            if (JObject.Parse(File.ReadAllText(path))["logs"] is not JArray logs)
                return ImmutableArray<string>.Empty;

            return logs
                .OfType<JObject>()
                .Where(f => (string)f["level"] == "Warning")
                .Select(f => (string)f["message"])
                .Where(f => !string.IsNullOrEmpty(f))
                .ToImmutableArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return ImmutableArray<string>.Empty;
        }
    }
}
