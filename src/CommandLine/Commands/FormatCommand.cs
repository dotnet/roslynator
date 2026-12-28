// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Roslynator.Formatting;
using Roslynator.Host.Mef;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

internal class FormatCommand : MSBuildWorkspaceCommand<FormatCommandResult>
{
    public FormatCommand(FormatCommandLineOptions options, in ProjectFilter projectFilter, FileSystemFilter fileSystemFilter) : base(projectFilter, fileSystemFilter)
    {
        Options = options;
    }

    public FormatCommandLineOptions Options { get; }

    public override async Task<FormatCommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        ImmutableArray<DocumentId> formattedDocuments;

        var options = new CodeFormatterOptions(fileSystemFilter: FileSystemFilter, includeGeneratedCode: Options.IncludeGeneratedCode);

        if (projectOrSolution.IsProject)
        {
            Project project = projectOrSolution.AsProject();

            formattedDocuments = (IsProjectSupported(project))
                ? await FormatProjectAsync(project, options, cancellationToken)
                : ImmutableArray<DocumentId>.Empty;
        }
        else
        {
            Solution solution = projectOrSolution.AsSolution();

            formattedDocuments = await FormatSolutionAsync(solution, options, cancellationToken);
        }

        return new FormatCommandResult((formattedDocuments.Length > 0) ? CommandStatus.NotSuccess : CommandStatus.Success, formattedDocuments.Length);
    }

    private async Task<ImmutableArray<DocumentId>> FormatSolutionAsync(Solution solution, CodeFormatterOptions options, CancellationToken cancellationToken)
    {
        string solutionDirectory = Path.GetDirectoryName(solution.FilePath);

        WriteLine($"Analyze solution '{solution.FilePath}'", ConsoleColors.Cyan, Verbosity.Minimal);

        Stopwatch stopwatch = Stopwatch.StartNew();

        ImmutableArray<Project> projects = FilterProjects(solution).Where(f => IsProjectSupported(f)).ToImmutableArray();

        var changedDocuments = new ConcurrentDictionary<DocumentId, Document>();

#if NETFRAMEWORK
        await Task.CompletedTask;

        Parallel.ForEach(
            projects,
            project =>
            {
                WriteLine($"  Analyze '{project.Name}'", Verbosity.Minimal);

                ISyntaxFactsService syntaxFacts = MefWorkspaceServices.Default.GetService<ISyntaxFactsService>(project.Language);

                Project newProject = CodeFormatter.FormatProjectAsync(project, syntaxFacts, options, cancellationToken).Result;

                ImmutableArray<DocumentId> formattedDocuments = CodeFormatter.GetFormattedDocumentsAsync(project, newProject, syntaxFacts).Result;

                foreach (DocumentId documentId in formattedDocuments)
                    changedDocuments[documentId] = newProject.GetDocument(documentId);

                WriteLine($"  Analyzed '{project.Name}'", Verbosity.Normal);
            });
#else
        await Parallel.ForEachAsync(
            projects,
            cancellationToken,
            async (project, cancellationToken) =>
            {
                WriteLine($"  Analyze '{project.Name}'", Verbosity.Minimal);

                ISyntaxFactsService syntaxFacts = MefWorkspaceServices.Default.GetService<ISyntaxFactsService>(project.Language);

                Project newProject = CodeFormatter.FormatProjectAsync(project, syntaxFacts, options, cancellationToken).Result;

                ImmutableArray<DocumentId> formattedDocuments = await CodeFormatter.GetFormattedDocumentsAsync(project, newProject, syntaxFacts);

                foreach (DocumentId documentId in formattedDocuments)
                    changedDocuments[documentId] = newProject.GetDocument(documentId);

                WriteLine($"  Analyzed '{project.Name}'", Verbosity.Normal);
            });
#endif

        Solution newSolution = solution;

        ImmutableArray<DocumentId>.Builder formattedDocumentIds = ImmutableArray.CreateBuilder<DocumentId>();

        // File can be included in more than one project (multi-targeted project, linked file).
        foreach (IGrouping<string, Document> documents in projects
            .SelectMany(f => f.Documents)
            .GroupBy(f => f.FilePath ?? f.Id.ToString(), (FileSystemHelpers.IsCaseSensitive) ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase))
        {
            if (!documents.Any(f => changedDocuments.ContainsKey(f.Id)))
                continue;

            Document document = documents.First();

            SourceText newText = (documents.Skip(1).Any())
                ? await FormatSharedFileAsync(documents, options, cancellationToken)
                : await changedDocuments[document.Id].GetTextAsync(cancellationToken);

            if (newText.ContentEquals(await document.GetTextAsync(cancellationToken)))
                continue;

            newSolution = newSolution.WithDocumentText(document.Id, newText);

            formattedDocumentIds.Add(document.Id);
            LogHelpers.WriteFormattedDocuments(ImmutableArray.Create(document.Id), document.Project, solutionDirectory);
        }

        if (formattedDocumentIds.Count > 0)
        {
            WriteLine($"Applying changes to solution '{solution.FilePath}'...", Verbosity.Normal);

            if (!solution.Workspace.TryApplyChanges(newSolution))
            {
                Debug.Fail($"Cannot apply changes to solution '{solution.FilePath}'");
                WriteLine($"Cannot apply changes to solution '{solution.FilePath}'", ConsoleColors.Yellow, Verbosity.Diagnostic);
            }
        }

        WriteSummary(formattedDocumentIds.Count);

        WriteLine(Verbosity.Minimal);
        LogHelpers.WriteElapsedTime($"Analyzed solution '{solution.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);

        return formattedDocumentIds.ToImmutable();
    }

    /// <summary>
    /// Formats a file that is included in more than one project. Each project can have different preprocessor symbols
    /// and formatter does not change disabled text so the output for one project is used as the input for the next one.
    /// </summary>
    private static async Task<SourceText> FormatSharedFileAsync(IEnumerable<Document> documents, CodeFormatterOptions options, CancellationToken cancellationToken)
    {
        SourceText text = null;

        foreach (Document document in documents)
        {
            Document newDocument = (text is null) ? document : document.WithText(text);

            ISyntaxFactsService syntaxFacts = MefWorkspaceServices.Default.GetService<ISyntaxFactsService>(document.Project.Language);

            newDocument = await CodeFormatter.FormatDocumentAsync(newDocument, syntaxFacts, options, cancellationToken);

            text = await newDocument.GetTextAsync(cancellationToken);
        }

        return text;
    }

    private static async Task<ImmutableArray<DocumentId>> FormatProjectAsync(Project project, CodeFormatterOptions options, CancellationToken cancellationToken)
    {
        Solution solution = project.Solution;

        string solutionDirectory = Path.GetDirectoryName(solution.FilePath);

        WriteLine($"  Analyze '{project.Name}'", Verbosity.Minimal);

        ISyntaxFactsService syntaxFacts = MefWorkspaceServices.Default.GetService<ISyntaxFactsService>(project.Language);

        Project newProject = await CodeFormatter.FormatProjectAsync(project, syntaxFacts, options, cancellationToken);

        ImmutableArray<DocumentId> formattedDocuments = await CodeFormatter.GetFormattedDocumentsAsync(project, newProject, syntaxFacts);

        LogHelpers.WriteFormattedDocuments(formattedDocuments, project, solutionDirectory);

        if (formattedDocuments.Length > 0)
        {
            Solution newSolution = newProject.Solution;

            WriteLine($"Applying changes to solution '{newSolution.FilePath}'...", Verbosity.Normal);

            if (!solution.Workspace.TryApplyChanges(newSolution))
            {
                Debug.Fail($"Cannot apply changes to solution '{newSolution.FilePath}'");
                WriteLine($"Cannot apply changes to solution '{newSolution.FilePath}'", ConsoleColors.Yellow, Verbosity.Diagnostic);
            }
        }

        WriteSummary(formattedDocuments.Length);

        return formattedDocuments;
    }

    protected override void ProcessResults(IList<FormatCommandResult> results)
    {
        if (results.Count <= 1)
            return;

        WriteSummary(results.Sum(f => f.Count));
    }

    private static void WriteSummary(int count)
    {
        WriteLine(Verbosity.Minimal);
        WriteLine($"{count} {((count == 1) ? "document" : "documents")} formatted", ConsoleColors.Green, Verbosity.Minimal);
    }
}
