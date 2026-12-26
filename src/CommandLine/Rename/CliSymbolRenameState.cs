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
using Microsoft.CodeAnalysis.Text;
using Roslynator.FindSymbols;
using Roslynator.Rename;
using static Roslynator.Logger;

namespace Roslynator.CommandLine.Rename;

internal class CliSymbolRenameState : SymbolRenameState
{
    private static readonly SymbolDisplayFormat _symbolDefinitionFormat = SymbolDisplayFormat.CSharpErrorMessageFormat.Update(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        parameterOptions: SymbolDisplayParameterOptions.IncludeParamsRefOut
            | SymbolDisplayParameterOptions.IncludeType
            | SymbolDisplayParameterOptions.IncludeName
            | SymbolDisplayParameterOptions.IncludeDefaultValue,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
            | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
            | SymbolDisplayMiscellaneousOptions.UseErrorTypeSymbolName);

    private readonly bool _renameOverloads;

    public CliSymbolRenameState(
        Solution solution,
        Func<ISymbol, bool> predicate,
        Func<ISymbol, string> getNewName,
        bool ask,
        bool interactive,
        int codeContext,
        CliCompilationErrorResolution errorResolution,
        SymbolRenamerOptions options) : base(solution, predicate, getNewName, options: options)
    {
        Ask = ask;
        Interactive = interactive;
        CodeContext = codeContext;
        ErrorResolution = errorResolution;
        DryRun = Options.DryRun;

        // Each overload is confirmed separately so renaming one must not rename the others.
        _renameOverloads = !ask && errorResolution != CliCompilationErrorResolution.Ask;
    }

    public bool Ask { get; set; }

    public bool Interactive { get; set; }

    public int CodeContext { get; }

    public bool DryRun { get; set; }

    public CliCompilationErrorResolution ErrorResolution { get; set; }

    public IUserDialog UserDialog { get; set; }

    protected override async Task RenameSymbolsAsync(
        ImmutableArray<ProjectId> projects,
        bool isSolution,
        CancellationToken cancellationToken = default)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        TimeSpan lastElapsed = TimeSpan.Zero;

        List<RenameScope> renameScopes = GetRenameScopes().ToList();
        for (int i = 0; i < renameScopes.Count; i++)
        {
            WriteLine($"Rename {GetScopePluralName(renameScopes[i])} {$"{i + 1}/{renameScopes.Count}"}", Verbosity.Minimal);

            for (int j = 0; j < projects.Length; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Project project = CurrentSolution.GetProject(projects[j]);

                WriteLine($"  Rename {GetScopePluralName(renameScopes[i])} in '{project.Name}' {$"{j + 1}/{projects.Length}"}", ConsoleColors.Cyan, Verbosity.Minimal);

                if (!isSolution)
                    CurrentDirectoryPath = Path.GetDirectoryName(project.FilePath);

                await AnalyzeProjectAsync(project, renameScopes[i], cancellationToken);

                LogHelpers.WriteElapsedTime($"  Renamed {GetScopePluralName(renameScopes[i])} in '{project.Name}'", stopwatch.Elapsed - lastElapsed, Verbosity.Normal);
            }
        }

        stopwatch.Stop();

        LogHelpers.WriteElapsedTime($"Renamed symbols in solution '{CurrentSolution.FilePath}'", stopwatch.Elapsed, Verbosity.Minimal);
    }

    public override async Task RenameSymbolsAsync(Project project, CancellationToken cancellationToken = default)
    {
        List<RenameScope> renameScopes = GetRenameScopes().ToList();

        for (int i = 0; i < renameScopes.Count; i++)
        {
            WriteLine($"Rename {GetScopePluralName(renameScopes[i])} {$"{i + 1}/{renameScopes.Count}"}", Verbosity.Minimal);

            await AnalyzeProjectAsync(project, renameScopes[i], cancellationToken);
        }
    }

    protected override async Task<SymbolRenameOutcome> RenameSymbolAsync(
        ISymbol symbol,
        string symbolId,
        List<string> ignoreIds,
        IFindSymbolService findSymbolService,
        TextSpan span,
        Document document,
        CancellationToken cancellationToken)
    {
        string text = DiagnosticFormatter.FormatSymbolDefinition(symbol, baseDirectoryPath: Path.GetDirectoryName(document.Project.FilePath), "    ", _symbolDefinitionFormat);

        WriteLine(text, ConsoleColors.Cyan, Verbosity.Normal);

        if (ShouldWrite(Verbosity.Detailed)
            || CodeContext >= 0)
        {
            SourceText sourceText = await document.GetTextAsync(cancellationToken);
            Verbosity verbosity = (CodeContext >= 0) ? Verbosity.Normal : Verbosity.Detailed;
            LogHelpers.WriteLineSpan(span, CodeContext, sourceText, "    ", verbosity);
        }

        Solution newSolution = null;
        string newName = GetNewName?.Invoke(symbol) ?? symbol.Name;
        // Do not ask for a new name after the answer 'No to All'.
        bool interactive = Interactive && (!DryRun || Options.DryRun);
        int compilerErrorCount = 0;
        var confirmed = false;

        while (true)
        {
            string newName2 = GetSymbolNewName(newName, symbol, findSymbolService, interactive: interactive);

            if (newName2 is null)
            {
                ignoreIds?.Add(symbolId);
                return new SymbolSkipped();
            }

            newName = newName2;

            WriteLine(
                $"    Rename '{symbol.Name}' to '{newName}'",
                (DryRun) ? ConsoleColors.DarkGray : ConsoleColors.Green,
                Verbosity.Minimal);

            if (DryRun)
            {
                // 'DryRun' is also set by the answer 'No to All'
                ignoreIds?.Add(symbolId);
                return new SymbolSkipped();
            }

            try
            {
                newSolution = await Microsoft.CodeAnalysis.Rename.Renamer.RenameSymbolAsync(
                    CurrentSolution,
                    symbol,
                    new Microsoft.CodeAnalysis.Rename.SymbolRenameOptions(RenameOverloads: _renameOverloads),
                    newName,
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                WriteLine($"    Cannot rename '{symbol.Name}' to '{newName}': {ex.Message}", ConsoleColors.Yellow, Verbosity.Normal);
#if DEBUG
                WriteLine(ex.ToString());
#endif
                ignoreIds?.Add(symbolId);
                return new SymbolSkipped();
            }

            if (ErrorResolution != CliCompilationErrorResolution.None)
            {
                Project newProject = newSolution.GetDocument(document.Id).Project;
                Compilation compilation = await newProject.GetCompilationAsync(cancellationToken);
                ImmutableArray<Diagnostic> errors = GetCompilerErrors(compilation, cancellationToken);

                if (errors.Any())
                {
                    Compilation oldCompilation = await document.Project.GetCompilationAsync(cancellationToken);
                    errors = ExceptExistingErrors(errors, GetCompilerErrors(oldCompilation, cancellationToken));
                }

                compilerErrorCount = errors.Length;

                LogHelpers.WriteCompilerErrors(
                    errors,
                    Path.GetDirectoryName(newProject.FilePath),
                    indentation: "    ");
            }

            if (compilerErrorCount > 0
                && ErrorResolution != CliCompilationErrorResolution.List)
            {
                if (ErrorResolution == CliCompilationErrorResolution.Fix)
                {
                    if (Console.IsInputRedirected)
                    {
                        WriteLine($"    Skip '{symbol.Name}': new name cannot be edited when standard input is redirected", ConsoleColors.Yellow, Verbosity.Minimal);
                        ignoreIds?.Add(symbolId);
                        return new SymbolSkipped();
                    }

                    interactive = true;
                    continue;
                }
                else if (ErrorResolution == CliCompilationErrorResolution.Skip)
                {
                    ignoreIds?.Add(symbolId);
                    return new SymbolSkipped();
                }
                else if (ErrorResolution == CliCompilationErrorResolution.Ask
                    && UserDialog is not null)
                {
                    switch (UserDialog.ShowDialog("Rename symbol?"))
                    {
                        case DialogResult.None:
                        case DialogResult.No:
                        {
                            ignoreIds?.Add(symbolId);
                            return new SymbolSkipped();
                        }
                        case DialogResult.NoToAll:
                        {
                            ErrorResolution = CliCompilationErrorResolution.Skip;
                            ignoreIds?.Add(symbolId);
                            return new SymbolSkipped();
                        }
                        case DialogResult.Yes:
                        {
                            confirmed = true;
                            break;
                        }
                        case DialogResult.YesToAll:
                        {
                            ErrorResolution = CliCompilationErrorResolution.None;
                            confirmed = true;
                            break;
                        }
                        default:
                        {
                            throw new InvalidOperationException();
                        }
                    }
                }
                else if (ErrorResolution == CliCompilationErrorResolution.Abort)
                {
                    throw new OperationCanceledException();
                }
                else
                {
                    throw new InvalidOperationException();
                }
            }

            break;
        }

        if (Ask
            && UserDialog is not null
            && !confirmed)
        {
            switch (UserDialog.ShowDialog("Rename symbol?"))
            {
                case DialogResult.None:
                case DialogResult.No:
                {
                    ignoreIds?.Add(symbolId);
                    return new SymbolSkipped();
                }
                case DialogResult.NoToAll:
                {
                    DryRun = true;
                    ignoreIds?.Add(symbolId);
                    return new SymbolSkipped();
                }
                case DialogResult.Yes:
                {
                    break;
                }
                case DialogResult.YesToAll:
                {
                    Ask = false;
                    break;
                }
                default:
                {
                    throw new InvalidOperationException();
                }
            }
        }

        return new SolutionRenamed(newName, newSolution);
    }

    private ImmutableArray<Diagnostic> GetCompilerErrors(Compilation compilation, CancellationToken cancellationToken)
    {
        return compilation.GetDiagnostics(cancellationToken)
            .Where(f => f.Severity == DiagnosticSeverity.Error
                && !Options.IgnoredCompilerDiagnosticIds.Contains(f.Id))
            .ToImmutableArray();
    }

    /// <summary>
    /// Returns errors that did not exist before the rename. Rename changes columns and messages but not lines.
    /// </summary>
    private static ImmutableArray<Diagnostic> ExceptExistingErrors(
        ImmutableArray<Diagnostic> errors,
        ImmutableArray<Diagnostic> existingErrors)
    {
        Dictionary<(string, string, int), int> existingCounts = existingErrors
            .GroupBy(f => GetKey(f))
            .ToDictionary(f => f.Key, f => f.Count());

        ImmutableArray<Diagnostic>.Builder newErrors = ImmutableArray.CreateBuilder<Diagnostic>();

        foreach (Diagnostic error in errors)
        {
            (string, string, int) key = GetKey(error);

            if (existingCounts.TryGetValue(key, out int count)
                && count > 0)
            {
                existingCounts[key] = count - 1;
            }
            else
            {
                newErrors.Add(error);
            }
        }

        return newErrors.ToImmutable();

        static (string, string, int) GetKey(Diagnostic diagnostic)
        {
            FileLinePositionSpan span = diagnostic.Location.GetLineSpan();

            return (diagnostic.Id, span.Path, span.StartLinePosition.Line);
        }
    }

    private static string GetSymbolNewName(
        string newName,
        ISymbol symbol,
        IFindSymbolService findSymbolService,
        bool interactive)
    {
        if (interactive)
        {
            bool isAttribute = symbol is INamedTypeSymbol typeSymbol
                && typeSymbol.InheritsFrom(MetadataNames.System_Attribute);

            while (true)
            {
                string newName2 = ConsoleUtility.ReadUserInput(newName, "    New name: ");

                if (string.IsNullOrEmpty(newName2))
                    return null;

                if (string.Equals(newName, newName2, StringComparison.Ordinal))
                    break;

                bool isValidIdentifier = findSymbolService.SyntaxFacts.IsValidIdentifier(newName2);

                if (isValidIdentifier
                    && (!isAttribute || newName2.EndsWith("Attribute")))
                {
                    newName = newName2;
                    break;
                }

                ConsoleOut.WriteLine(
                    (!isValidIdentifier)
                        ? "    New name is invalid"
                        : "    New name is invalid, attribute name must end with 'Attribute'",
                    ConsoleColor.Yellow);
            }
        }

        if (string.Equals(symbol.Name, newName, StringComparison.Ordinal))
            return null;

        if (!interactive)
        {
            if (!findSymbolService.SyntaxFacts.IsValidIdentifier(newName))
            {
                WriteLine($"    New name is invalid: {newName}", ConsoleColors.Yellow, Verbosity.Minimal);
                return null;
            }

            if (symbol is INamedTypeSymbol typeSymbol
                && typeSymbol.InheritsFrom(MetadataNames.System_Attribute)
                && !newName.EndsWith("Attribute"))
            {
                WriteLine($"    New name is invalid: {newName}. Attribute name must end with 'Attribute'.", ConsoleColors.Yellow, Verbosity.Minimal);
                return null;
            }
        }

        return newName;
    }

    private static string GetScopePluralName(RenameScope scope)
    {
        return scope switch
        {
            RenameScope.Type => "types",
            RenameScope.Member => "members",
            RenameScope.Local => "locals",
            _ => throw new InvalidOperationException($"Unknown enum value '{scope}'."),
        };
    }
}
