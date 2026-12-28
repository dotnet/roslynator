// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Roslynator.CommandLine.Rules;

/// <summary>
/// Changes config files of a project in memory. Files on a disk are not changed.
/// </summary>
internal static class ProjectConfigEditor
{
    public static Project WithConfigFile(Project project, string path, string content)
    {
        SourceText text = SourceText.From(content);

        AnalyzerConfigDocument document = project.AnalyzerConfigDocuments.FirstOrDefault(f => f.FilePath == path);

        return (document is not null)
            ? project.Solution.WithAnalyzerConfigDocumentText(document.Id, text).GetProject(project.Id)
            : project.AddAnalyzerConfigDocument(Path.GetFileName(path), text, filePath: path).Project;
    }

    /// <summary>
    /// Applies edits to projects that use changed files. A file that does not exist is added to all projects.
    /// </summary>
    public static IEnumerable<Project> ApplyEdits(IEnumerable<Project> projects, RulesConfiguration configuration, IEnumerable<ConfigFileEdit> edits)
    {
        List<(string Path, string Content, bool Exists)> files = edits
            .GroupBy(f => f.FilePath)
            .Select(f =>
            {
                ConfigFile file = configuration.Files.FirstOrDefault(file => file.Path == f.Key);

                return (f.Key, (file ?? ConfigFile.Parse(f.Key, "")).ApplyEdits(f), file is not null);
            })
            .ToList();

        foreach (Project project in projects)
        {
            Project newProject = project;

            foreach ((string path, string content, bool exists) in files)
            {
                if (!exists
                    || project.AnalyzerConfigDocuments.Any(f => f.FilePath == path))
                {
                    newProject = WithConfigFile(newProject, path, content);
                }
            }

            yield return newProject;
        }
    }
}
