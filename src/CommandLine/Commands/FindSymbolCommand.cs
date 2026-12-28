// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Roslynator.CSharp;
using Roslynator.FindSymbols;
using Roslynator.Host.Mef;
using static Roslynator.Logger;

namespace Roslynator.CommandLine;

internal class FindSymbolCommand : MSBuildWorkspaceCommand<CommandResult>
{
    private static readonly SymbolDisplayFormat _nameAndContainingTypesSymbolDisplayFormat = SymbolDisplayFormat.CSharpErrorMessageFormat.Update(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        parameterOptions: SymbolDisplayParameterOptions.IncludeParamsRefOut
            | SymbolDisplayParameterOptions.IncludeType
            | SymbolDisplayParameterOptions.IncludeName
            | SymbolDisplayParameterOptions.IncludeDefaultValue,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
            | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
            | SymbolDisplayMiscellaneousOptions.UseErrorTypeSymbolName);

    private static readonly MetadataName _internalsVisibleToAttribute = MetadataName.Parse("System.Runtime.CompilerServices.InternalsVisibleToAttribute");

    public FindSymbolCommand(
        FindSymbolCommandLineOptions options,
        SymbolFinderOptions symbolFinderOptions,
        in ProjectFilter projectFilter,
        FileSystemFilter fileSystemFilter) : base(projectFilter, fileSystemFilter)
    {
        Options = options;
        SymbolFinderOptions = symbolFinderOptions;
    }

    public FindSymbolCommandLineOptions Options { get; }

    public SymbolFinderOptions SymbolFinderOptions { get; }

    public override async Task<CommandResult> ExecuteAsync(ProjectOrSolution projectOrSolution, CancellationToken cancellationToken = default)
    {
        ImmutableArray<ISymbol> allSymbols;

        if (projectOrSolution.IsProject)
        {
            Project project = projectOrSolution.AsProject();

            WriteLine($"Analyze '{project.Name}'", Verbosity.Minimal);

            allSymbols = await AnalyzeProject(project, SymbolFinderOptions, cancellationToken);

            ImmutableArray<ISymbol> symbolsToRemove = await ExcludePossiblyUsedSymbolsAsync(allSymbols, project, cancellationToken);

            if (Options.Remove
                && symbolsToRemove.Any())
            {
                Project newProject = await RemoveSymbolsAsync(symbolsToRemove, project, cancellationToken);

                if (!project.Solution.Workspace.TryApplyChanges(newProject.Solution))
                    WriteLine("Cannot remove symbols from a project", ConsoleColors.Yellow, Verbosity.Detailed);
            }
        }
        else
        {
            Solution solution = projectOrSolution.AsSolution();

            WriteLine($"Analyze solution '{solution.FilePath}'", Verbosity.Minimal);

            ImmutableArray<ISymbol>.Builder symbols = ImmutableArray.CreateBuilder<ISymbol>();

            Stopwatch stopwatch = Stopwatch.StartNew();

            foreach (ProjectId projectId in FilterProjects(
                solution,
                s => s
                    .GetProjectDependencyGraph()
                    .GetTopologicallySortedProjects(cancellationToken)
                    .ToImmutableArray())
                .Select(f => f.Id))
            {
                cancellationToken.ThrowIfCancellationRequested();

                Project project = solution.GetProject(projectId);

                WriteLine($"  Analyze '{project.Name}'", Verbosity.Minimal);

                ImmutableArray<ISymbol> projectSymbols = await AnalyzeProject(project, SymbolFinderOptions, cancellationToken);

                if (!projectSymbols.Any())
                    continue;

                int maxKindLength = projectSymbols
                    .Select(f => f.GetSymbolGroup())
                    .Distinct()
                    .Max(f => f.ToString().Length);

                foreach (ISymbol symbol in projectSymbols.OrderBy(f => f, SymbolDefinitionComparer.SystemFirst))
                {
                    WriteSymbol(symbol, Verbosity.Normal, indentation: "    ", padding: maxKindLength);
                }

                ImmutableArray<ISymbol> symbolsToRemove = await ExcludePossiblyUsedSymbolsAsync(projectSymbols, project, cancellationToken);

                if (Options.Remove
                    && symbolsToRemove.Any())
                {
                    project = await RemoveSymbolsAsync(symbolsToRemove, project, cancellationToken);

                    if (!solution.Workspace.TryApplyChanges(project.Solution))
                        WriteLine("Cannot remove symbols from a solution", ConsoleColors.Yellow, Verbosity.Detailed);

                    solution = solution.Workspace.CurrentSolution;
                }

                symbols.AddRange(projectSymbols);
            }

            stopwatch.Stop();

            allSymbols = symbols?.ToImmutableArray() ?? ImmutableArray<ISymbol>.Empty;

            LogHelpers.WriteElapsedTime($"Analyzed solution '{solution.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);
        }

        if (allSymbols.Any())
        {
            Dictionary<SymbolGroup, int> countByGroup = allSymbols
                .GroupBy(f => f.GetSymbolGroup())
                .OrderByDescending(f => f.Count())
                .ThenBy(f => f.Key)
                .ToDictionary(f => f.Key, f => f.Count());

            int maxKindLength = countByGroup.Max(f => f.Key.ToString().Length);
            int maxCountLength = countByGroup.Max(f => f.Value.ToString().Length);

            WriteLine(Verbosity.Normal);

            foreach (ISymbol symbol in allSymbols.OrderBy(f => f, SymbolDefinitionComparer.SystemFirst))
            {
                WriteSymbol(symbol, Verbosity.Normal, colorNamespace: true, padding: maxKindLength);
            }

            WriteLine(Verbosity.Normal);

            foreach (KeyValuePair<SymbolGroup, int> kvp in countByGroup)
            {
                WriteLine($"{kvp.Value.ToString().PadLeft(maxCountLength)} {kvp.Key.ToString().ToLowerInvariant()} symbols", Verbosity.Normal);
            }
        }

        WriteLine(Verbosity.Minimal);
        WriteLine($"{allSymbols.Length} {((allSymbols.Length == 1) ? "symbol" : "symbols")} found", ConsoleColors.Green, Verbosity.Minimal);

        return CommandResults.Success;
    }

    private static Task<ImmutableArray<ISymbol>> AnalyzeProject(
        Project project,
        SymbolFinderOptions options,
        CancellationToken cancellationToken)
    {
        if (!project.SupportsCompilation)
        {
            WriteLine("  Project does not support compilation", Verbosity.Normal);
            return Task.FromResult(ImmutableArray<ISymbol>.Empty);
        }

        if (!MefWorkspaceServices.Default.SupportedLanguages.Contains(project.Language))
        {
            WriteLine($"  Language '{project.Language}' is not supported", Verbosity.Normal);
            return Task.FromResult(ImmutableArray<ISymbol>.Empty);
        }

        return SymbolFinder.FindSymbolsAsync(project, options, cancellationToken);
    }

    /// <summary>
    /// Excludes symbols that are reported as unused but can be used in a project that has no compilation (F# project)
    /// and thus cannot be searched for references.
    /// </summary>
    private async Task<ImmutableArray<ISymbol>> ExcludePossiblyUsedSymbolsAsync(
        ImmutableArray<ISymbol> symbols,
        Project project,
        CancellationToken cancellationToken)
    {
        if (!SymbolFinderOptions.Unused
            || project.Solution.Projects.All(f => f.SupportsCompilation))
        {
            return symbols;
        }

        var unusedSymbols = new List<ISymbol>();
        var possiblyUsedSymbols = new List<ISymbol>();
        var unsearchableProjects = new HashSet<Project>();

        foreach (ISymbol symbol in symbols)
        {
            ImmutableArray<Project> projects = await FindUnsearchableProjectsAsync(symbol, project, cancellationToken);

            if (projects.Any())
            {
                possiblyUsedSymbols.Add(symbol);
                unsearchableProjects.UnionWith(projects);
            }
            else
            {
                unusedSymbols.Add(symbol);
            }
        }

        if (possiblyUsedSymbols.Count > 0)
        {
            string symbolText = (possiblyUsedSymbols.Count == 1) ? "symbol" : "symbols";
            string resultText = (Options.Remove) ? "not removed" : "may be used";
            string projectText = (unsearchableProjects.Count == 1) ? "project" : "projects";
            string projectNames = string.Join(", ", unsearchableProjects.OrderBy(f => f.Name).Select(f => $"'{f.Name}' ({f.Language})"));

            WriteLine(
                $"    {possiblyUsedSymbols.Count} {symbolText} {resultText} because references from {projectText} {projectNames} cannot be searched",
                Colors.Message_Warning,
                Verbosity.Minimal);

            if (Options.Remove)
            {
                int maxKindLength = possiblyUsedSymbols.Max(f => f.GetSymbolGroup().ToString().Length);

                foreach (ISymbol symbol in possiblyUsedSymbols.OrderBy(f => f, SymbolDefinitionComparer.SystemFirst))
                    WriteSymbol(symbol, Verbosity.Normal, indentation: "      ", padding: maxKindLength);
            }
        }

        return unusedSymbols.ToImmutableArray();
    }

    private static async Task<ImmutableArray<Project>> FindUnsearchableProjectsAsync(
        ISymbol symbol,
        Project project,
        CancellationToken cancellationToken)
    {
        Visibility visibility = symbol.GetVisibility();

        if (visibility == Visibility.Private)
            return ImmutableArray<Project>.Empty;

        Solution solution = project.Solution;
        ProjectDependencyGraph dependencyGraph = solution.GetProjectDependencyGraph();

        // A file can be shared by multiple projects (typically a project with multiple target frameworks).
        IEnumerable<ProjectId> declaringProjectIds = symbol.DeclaringSyntaxReferences
            .Select(f => project.GetDocument(f.SyntaxTree))
            .Where(f => f is not null)
            .SelectMany(f => f.GetLinkedDocumentIds())
            .Select(f => f.ProjectId)
            .Append(project.Id)
            .Distinct();

        ImmutableArray<Project>.Builder projects = ImmutableArray.CreateBuilder<Project>();

        foreach (ProjectId declaringProjectId in declaringProjectIds)
        {
            foreach (ProjectId dependentProjectId in dependencyGraph.GetProjectsThatTransitivelyDependOnThisProject(declaringProjectId))
            {
                Project dependentProject = solution.GetProject(dependentProjectId);

                if (!dependentProject.SupportsCompilation
                    && (visibility == Visibility.Public
                        || await IsInternalsVisibleToAsync(solution.GetProject(declaringProjectId), dependentProject, cancellationToken)))
                {
                    projects.Add(dependentProject);
                }
            }
        }

        return projects.ToImmutableArray();
    }

    private static async Task<bool> IsInternalsVisibleToAsync(
        Project project,
        Project dependentProject,
        CancellationToken cancellationToken)
    {
        Compilation compilation = await project.GetCompilationAsync(cancellationToken);

        // Assembly name of an unsupported project is not known to the workspace (it is set to the name of a project file).
        string outputName = Path.GetFileNameWithoutExtension(dependentProject.OutputFilePath);

        return compilation.Assembly
            .GetAttributes()
            .Any(f => f.AttributeClass?.HasMetadataName(_internalsVisibleToAttribute) == true
                && f.ConstructorArguments.Length == 1
                && f.ConstructorArguments[0].Value is string value
                && IsDependentAssembly(value));

        bool IsDependentAssembly(string value)
        {
            // Value can contain a public key: "Name, PublicKey=..."
            string name = value.Split(',')[0].Trim();

            return string.Equals(name, dependentProject.AssemblyName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, outputName, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task<Project> RemoveSymbolsAsync(
        ImmutableArray<ISymbol> symbols,
        Project project,
        CancellationToken cancellationToken)
    {
        foreach (IGrouping<DocumentId, (ISymbol Symbol, SyntaxReference Reference)> grouping in symbols
            .SelectMany(s => s.DeclaringSyntaxReferences.Select(r => (Symbol: s, Reference: r)))
            .GroupBy(f => project.GetDocument(f.Reference.SyntaxTree)!.Id))
        {
            foreach ((ISymbol symbol, SyntaxReference reference) in grouping.OrderByDescending(f => f.Reference.Span.Start))
            {
                Document document = project.GetDocument(grouping.Key);

                if (document is null)
                {
                    Debug.Fail($"Document not found for a symbol declaration '{symbol.ToDisplayString(SymbolDisplayFormats.Test)}'");
                    continue;
                }

                SyntaxNode root = await document.GetSyntaxRootAsync(cancellationToken);
                SyntaxNode node = root.FindNode(reference.Span);

                if (node is MemberDeclarationSyntax memberDeclaration)
                {
                    Document newDocument = await document.RemoveMemberAsync(memberDeclaration, cancellationToken);
                    project = newDocument.Project;
                }
                else if (node is VariableDeclaratorSyntax
                    && node.Parent is VariableDeclarationSyntax variableDeclaration
                    && node.Parent.Parent is FieldDeclarationSyntax fieldDeclaration)
                {
                    if (variableDeclaration.Variables.Count == 1)
                    {
                        Document newDocument = await document.RemoveMemberAsync(fieldDeclaration, cancellationToken);
                        project = newDocument.Project;
                    }
                }
                else
                {
                    Debug.Fail(node.Kind().ToString());
                }
            }
        }

        return project;
    }

    private static void WriteSymbol(
        ISymbol symbol,
        Verbosity verbosity,
        string indentation = "",
        bool colorNamespace = true,
        int padding = 0)
    {
        if (!ShouldWrite(verbosity))
            return;

        Write(indentation, verbosity);

        string kindText = symbol.GetSymbolGroup().ToString().ToLowerInvariant();

        if (symbol.IsKind(SymbolKind.NamedType))
        {
            Write(kindText, ConsoleColors.Cyan, verbosity);
        }
        else
        {
            Write(kindText, verbosity);
        }

        Write(' ', padding - kindText.Length + 1, verbosity);

        string namespaceText = symbol.ContainingNamespace.ToDisplayString();

        if (namespaceText.Length > 0)
        {
            if (colorNamespace)
            {
                Write(namespaceText, ConsoleColors.DarkGray, verbosity);
                Write(".", ConsoleColors.DarkGray, verbosity);
            }
            else
            {
                Write(namespaceText, verbosity);
                Write(".", verbosity);
            }
        }

        WriteLine(symbol.ToDisplayString(_nameAndContainingTypesSymbolDisplayFormat), verbosity);
    }
}
