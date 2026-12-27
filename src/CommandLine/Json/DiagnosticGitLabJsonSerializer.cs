using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Roslynator.CommandLine.GitLab;
using Roslynator.Diagnostics;

namespace Roslynator.CommandLine.Json;

internal static class DiagnosticGitLabJsonSerializer
{
    private static readonly JsonSerializerSettings _jsonSerializerSettings = new()
    {
        Formatting = Newtonsoft.Json.Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        ContractResolver = new DefaultContractResolver()
        {
            NamingStrategy = new CamelCaseNamingStrategy(),
        },
    };

    public static void Serialize(
        IList<AnalyzeCommandResult> results,
        string filePath,
        IFormatProvider formatProvider = null)
    {
        var reportItems = new List<GitLabIssue>();

        // Paths in the report have to be relative to the same directory, otherwise files from different projects could have the same path
        string commonDirectoryPath = GetCommonDirectoryPath(results);

        foreach (AnalyzeCommandResult commandResult in results)
        {
            string baseDirectoryPath = commonDirectoryPath ?? commandResult.RootDirectoryPath;

            foreach (ProjectAnalysisResult result in commandResult.AnalysisResults)
            {
                foreach (DiagnosticInfo diagnostic in result.CompilerDiagnostics.Concat(result.Diagnostics))
                {
                    GitLabIssueLocation location = null;
                    if (diagnostic.LineSpan.IsValid)
                    {
                        location = new GitLabIssueLocation()
                        {
                            Path = FormatPath(diagnostic.LineSpan.Path, baseDirectoryPath),
                            Lines = new GitLabLocationLines()
                            {
                                Begin = diagnostic.LineSpan.StartLinePosition.Line + 1,
                            },
                        };
                    }

                    var severity = "minor";
                    severity = diagnostic.Severity switch
                    {
                        DiagnosticSeverity.Warning => "major",
                        DiagnosticSeverity.Error => "critical",
                        _ => "minor",
                    };

                    string issueFingerPrint = $"{diagnostic.Descriptor.Id}-{diagnostic.Severity}-{location?.Path}-{location?.Lines.Begin}";
                    byte[] source = Encoding.UTF8.GetBytes(issueFingerPrint);
                    byte[] hashBytes;
#if NETFRAMEWORK
                    using (var sha256 = SHA256.Create())
                        hashBytes = sha256.ComputeHash(source);
#else
                    hashBytes = SHA256.HashData(source);
#endif
#pragma warning disable CA1872 // Use Convert.ToHexString instead of BitConverter.ToString
                    issueFingerPrint = BitConverter.ToString(hashBytes)
                        .Replace("-", "")
                        .ToLowerInvariant();
#pragma warning restore CA1872

                    reportItems.Add(new GitLabIssue()
                    {
                        Type = "issue",
                        Fingerprint = issueFingerPrint,
                        CheckName = diagnostic.Descriptor.Id,
                        Description = diagnostic.Descriptor.Title.ToString(formatProvider),
                        Severity = severity,
                        Location = location,
                        Categories = new string[] { diagnostic.Descriptor.Category },
                    });
                }
            }
        }

        string report = JsonConvert.SerializeObject(reportItems, _jsonSerializerSettings);

        File.WriteAllText(filePath, report, Encodings.UTF8NoBom);
    }

    private static string GetCommonDirectoryPath(IList<AnalyzeCommandResult> results)
    {
        string commonPath = null;

        foreach (AnalyzeCommandResult result in results)
        {
            if (string.IsNullOrEmpty(result.RootDirectoryPath)
                || !FileSystemHelpers.TryGetNormalizedFullPath(result.RootDirectoryPath, out string path))
            {
                return null;
            }

            commonPath ??= path;

            while (!IsSameOrSubdirectory(path, commonPath))
            {
                commonPath = Path.GetDirectoryName(commonPath);

                // There is no common directory, e.g. paths are on different drives
                if (commonPath is null)
                    return null;
            }
        }

        return commonPath;

        static bool IsSameOrSubdirectory(string path, string directoryPath)
        {
            return string.Equals(path, directoryPath, FileSystemHelpers.Comparison)
                || path.StartsWith(EnsureTrailingSeparator(directoryPath), FileSystemHelpers.Comparison);
        }
    }

    private static string FormatPath(string path, string baseDirectoryPath)
    {
        // Path that is not rooted can come from a #line directive or from a source generator
        if (!string.IsNullOrEmpty(baseDirectoryPath)
            && Path.IsPathRooted(path)
            && FileSystemHelpers.TryGetNormalizedFullPath(path, out string normalizedPath)
            && FileSystemHelpers.TryGetNormalizedFullPath(baseDirectoryPath, out string normalizedBase))
        {
            // Trailing separator prevents matching a sibling directory, e.g. 'App.Shared' when the base directory is 'App'
            path = PathUtilities.TrimStart(normalizedPath, EnsureTrailingSeparator(normalizedBase));
        }

        return path.Replace('\\', '/');
    }

    private static string EnsureTrailingSeparator(string path)
    {
        return (FileSystemHelpers.IsDirectorySeparator(path[path.Length - 1]))
            ? path
            : path + Path.DirectorySeparatorChar;
    }
}
