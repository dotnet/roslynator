// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.FileSystemGlobbing;

namespace Roslynator;

internal sealed class FileSystemFilter
{
#if DEBUG
    private static readonly object _lock = new();
#endif

    // 'Matcher' never matches a file outside the root directory so these patterns are matched separately.
    private readonly ImmutableArray<OutsidePattern> _outsideInclude;
    private readonly ImmutableArray<OutsidePattern> _outsideExclude;

    private FileSystemFilter(
        Matcher matcher,
        ImmutableArray<OutsidePattern> outsideInclude,
        ImmutableArray<OutsidePattern> outsideExclude)
    {
        Matcher = matcher;
        _outsideInclude = outsideInclude;
        _outsideExclude = outsideExclude;
    }

    public Matcher Matcher { get; }

    public string? RootDirectoryPath { get; set; }

    private static StringComparison PathComparison
        => (FileSystemHelpers.IsCaseSensitive) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    public static FileSystemFilter? CreateOrDefault(
        IEnumerable<string> include,
        IEnumerable<string> exclude)
    {
        if (!include.Any()
            && !exclude.Any())
        {
            return null;
        }

        var matcher = new Matcher(PathComparison);

        if (include.Any())
        {
            matcher.AddIncludePatterns(include);
        }
        else
        {
            matcher.AddInclude("**");
        }

        if (exclude.Any())
            matcher.AddExcludePatterns(exclude);

        return new FileSystemFilter(
            matcher,
            OutsidePattern.CreateMany((include.Any()) ? include : ["**"], isExclude: false),
            OutsidePattern.CreateMany(exclude, isExclude: true));
    }

    public bool IsMatch(ISymbol symbol)
    {
        Debug.Assert(!symbol.IsKind(SymbolKind.Namespace), symbol.Kind.ToString());

        bool isMatch = symbol.IsKind(SymbolKind.Namespace)
            || symbol.Locations.All(f => f.SourceTree is null || IsMatchCore(f.SourceTree.FilePath));

#if DEBUG
        if (!isMatch
            && Logger.ShouldWrite(Verbosity.Diagnostic))
        {
            lock (_lock)
                Logger.WriteLine($"Excluding symbol '{symbol.ToDisplayString(SymbolDisplayFormats.FullName)}'", ConsoleColors.DarkGray, Verbosity.Diagnostic);
        }
#endif
        return isMatch;
    }

    public bool IsMatch(string filePath)
    {
        bool isMatch = IsMatchCore(filePath);
#if DEBUG
        if (!isMatch
            && Logger.ShouldWrite(Verbosity.Diagnostic))
        {
            lock (_lock)
                Logger.WriteLine($"Excluding file '{filePath}'", ConsoleColors.DarkGray, Verbosity.Diagnostic);
        }
#endif
        return isMatch;
    }

    private bool IsMatchCore(string filePath)
    {
        if (RootDirectoryPath is null)
            return Matcher.Match(filePath).HasMatches;

        string fullPath = Path.GetFullPath(filePath);
        string rootPath = Path.GetFullPath(RootDirectoryPath);

        if (ContainsFile(rootPath, fullPath))
            return Matcher.Match(rootPath, fullPath).HasMatches;

        return _outsideInclude.Any(f => f.IsMatch(rootPath, fullPath))
            && !_outsideExclude.Any(f => f.IsMatch(rootPath, fullPath));
    }

    private static bool ContainsFile(string directoryPath, string filePath)
    {
        // root directory such as '/' or 'C:\' already ends with a separator
        if (!FileSystemHelpers.IsDirectorySeparator(directoryPath[directoryPath.Length - 1]))
            directoryPath += Path.DirectorySeparatorChar;

        return filePath.StartsWith(directoryPath, PathComparison);
    }

    /// <summary>
    /// Pattern that can match a file outside the root directory:
    /// <list type="bullet">
    /// <item><description>Pattern that starts with '../' is relative to the root directory.</description></item>
    /// <item><description>Pattern that starts with '**' is relative to the closest directory that contains both the root directory and the file
    /// (or to the root of the drive if there is no such directory).</description></item>
    /// </list>
    /// </summary>
    private sealed class OutsidePattern
    {
        private readonly Matcher _matcher;
        private readonly int _parentCount;
        private readonly bool _isExclude;

        private OutsidePattern(string pattern, int parentCount, bool isExclude)
        {
            _matcher = new Matcher(PathComparison);
            _parentCount = parentCount;
            _isExclude = isExclude;

            // include and exclude patterns have different semantics, for example only exclude pattern 'A' matches content of a directory 'A'
            if (isExclude)
            {
                _matcher.AddInclude("**");
                _matcher.AddExclude(pattern);
            }
            else
            {
                _matcher.AddInclude(pattern);
            }
        }

        public static ImmutableArray<OutsidePattern> CreateMany(IEnumerable<string> patterns, bool isExclude)
        {
            ImmutableArray<OutsidePattern>.Builder builder = ImmutableArray.CreateBuilder<OutsidePattern>();

            foreach (string value in patterns)
            {
                string pattern = value.Replace('\\', '/').TrimStart('/');
                int parentCount = 0;

                while (pattern == ".."
                    || pattern.StartsWith("../", StringComparison.Ordinal))
                {
                    pattern = pattern.Substring(2).TrimStart('/');
                    parentCount++;
                }

                if (parentCount > 0
                    || pattern.StartsWith("**", StringComparison.Ordinal))
                {
                    builder.Add(new OutsidePattern((pattern.Length > 0) ? pattern : "**", parentCount, isExclude));
                }
            }

            return builder.ToImmutable();
        }

        public bool IsMatch(string rootPath, string filePath)
        {
            string? directoryPath = GetBaseDirectoryPath(rootPath, filePath);

            if (directoryPath is null)
                return false;

            // 'Matcher' compares path of the directory case-sensitively so take it from the file path
            directoryPath = filePath.Substring(0, directoryPath.Length);

            return _matcher.Match(directoryPath, filePath).HasMatches != _isExclude;
        }

        private string? GetBaseDirectoryPath(string rootPath, string filePath)
        {
            string? directoryPath = rootPath;

            if (_parentCount > 0)
            {
                for (int i = 0; i < _parentCount; i++)
                    directoryPath = Path.GetDirectoryName(directoryPath) ?? directoryPath;

                return (ContainsFile(directoryPath, filePath)) ? directoryPath : null;
            }

            while (directoryPath is not null
                && !ContainsFile(directoryPath, filePath))
            {
                directoryPath = Path.GetDirectoryName(directoryPath);
            }

            return directoryPath ?? Path.GetPathRoot(filePath);
        }
    }
}
