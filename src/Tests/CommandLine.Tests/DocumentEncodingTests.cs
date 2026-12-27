// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.CodeFixes;
using Roslynator.CommandLine.Rename;
using Roslynator.FindSymbols;
using Roslynator.Rename;
using Roslynator.Spelling;
using Xunit;

namespace Roslynator.CommandLine.Tests;

public sealed class DocumentEncodingTests : IDisposable
{
    // Byte 0x8E is a letter in windows-1250 but it is not valid in UTF-8.
    private const string InvalidComment = "// \u008E\n";

    // File can legitimately contain replacement character.
    private static readonly string _validComment = $"// {(char)0xFFFD}\n";

    private readonly AdhocWorkspace _workspace = new();

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("roslynator");

    private readonly Project _project;

    public DocumentEncodingTests()
    {
        _project = _workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "A",
            "A",
            LanguageNames.CSharp,
            filePath: Path.Combine(_directory.FullName, "A.csproj"),
            compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));
    }

    public void Dispose()
    {
        _workspace.Dispose();
        _directory.Delete(recursive: true);
    }

    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    [InlineData("utf-32")]
    [InlineData("latin1")]
    public async Task Verify_ValidFile_Success(string encodingName)
    {
        Encoding encoding = Encoding.GetEncoding(encodingName);
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes(_validComment)];

        Assert.True(await DocumentEncoding.VerifyDocumentAsync(AddDocument("A.cs", bytes, encoding)));
    }

    [Fact]
    public async Task Verify_InvalidFile_Fail()
    {
        Assert.False(await DocumentEncoding.VerifyDocumentAsync(AddInvalidDocument("A.cs", "")));
    }

    [Fact]
    public async Task Format_InvalidFileSkipped()
    {
        Document valid = AddValidDocument("A.cs", "class  A { }");
        Document invalid = AddInvalidDocument("B.cs", "class  B { }");

        var command = new FormatCommand(new FormatCommandLineOptions(), CreateProjectFilter(), fileSystemFilter: null);

        FormatCommandResult result = await command.ExecuteAsync(CurrentProject);

        Assert.Equal(1, result.Count);
        Assert.True(await IsChangedAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    [Fact]
    public async Task Fix_InvalidFileSkipped()
    {
        Document valid = AddValidDocument("A.cs", "class A { void M() { int x; } }");
        Document invalid = AddInvalidDocument("B.cs", "class B { void M() { int x; } }");

        await FixAsync();

        Assert.True(await IsChangedAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    [Fact]
    public async Task Fix_FileBanner_InvalidFileSkipped()
    {
        Document valid = AddValidDocument("A.cs", "class A { }");
        Document invalid = AddInvalidDocument("B.cs", "class B { }");

        await FixAsync("banner");

        Assert.True(await IsChangedAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    [Fact]
    public async Task Rename_SymbolReferencedInInvalidFileSkipped()
    {
        Document valid = AddValidDocument("A.cs", "class T1 { } class T2 { }");
        Document invalid = AddInvalidDocument("B.cs", "class B { T1 P { get; } }");

        var state = new CliSymbolRenameState(
            _workspace.CurrentSolution,
            predicate: symbol => symbol.Name is "T1" or "T2",
            getNewName: symbol => symbol.Name + "_new",
            ask: false,
            interactive: false,
            codeContext: -1,
            errorResolution: CliCompilationErrorResolution.None,
            userDialog: null,
            options: new SymbolRenamerOptions());

        await state.RenameSymbolsAsync(CurrentProject);

        Assert.Equal(_validComment + "class T1 { } class T2_new { }", await GetCurrentTextAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    [Fact]
    public async Task FindSymbol_Remove_InvalidFileSkipped()
    {
        Document valid = AddValidDocument("A.cs", "class A { static void Main() { } private static void Unused() { } }");
        Document invalid = AddInvalidDocument("B.cs", "class B { static void Main() { } private static void Unused() { } }");

        var command = new FindSymbolCommand(
            new FindSymbolCommandLineOptions() { Remove = true, Unused = true },
            new SymbolFinderOptions(unused: true),
            CreateProjectFilter(),
            fileSystemFilter: null);

        await command.ExecuteAsync(_workspace.CurrentSolution);

        Assert.True(await IsChangedAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    [Theory]
    [InlineData((int)SpellingScopeFilter.Literal, "class {0} {{ string P => \"second\"; }}")]
    [InlineData((int)SpellingScopeFilter.Type, "class {0}second {{ }}")]
    public async Task Spellcheck_InvalidFileSkipped(int scopeFilter, string source)
    {
        Document valid = AddValidDocument("A.cs", string.Format(source, "A_"));
        Document invalid = AddInvalidDocument("B.cs", string.Format(source, "B_"));

        var command = new SpellcheckCommand(
            new SpellcheckCommandLineOptions() { MinWordLength = 3, MaxWordLength = int.MaxValue },
            CreateProjectFilter(),
            fileSystemFilter: null,
            spellingData: new SpellingData(
                WordList.Default,
                WordList.Default,
                FixList.Empty.Add("second", new SpellingFix("replacement", SpellingFixKind.Predefined))),
            visibility: Visibility.Public,
            scopeFilter: (SpellingScopeFilter)scopeFilter);

        SpellcheckCommandResult result = await command.ExecuteAsync(CurrentProject);

        Assert.Equal(CommandStatus.NotSuccess, result.Status);
        Assert.Contains(result.SpellingResults, f => f.HasFix);
        Assert.Contains(result.SpellingResults, f => !f.HasFix);
        Assert.True(await IsChangedAsync(valid));
        Assert.False(await IsChangedAsync(invalid));
    }

    private Project CurrentProject => _workspace.CurrentSolution.GetProject(_project.Id);

    private static ProjectFilter CreateProjectFilter() => new(null, null, null, null, null);

    private async Task FixAsync(string fileBanner = null)
    {
        var options = new FixCommandLineOptions()
        {
            AnalyzerAssemblies = new string[] { typeof(FixCommandTests).Assembly.Location },
            BatchSize = -1,
            FileBanner = fileBanner,
            MaxIterations = -1,
        };

        var command = new FixCommand(
            options,
            severityLevel: CodeFixerOptions.Default.SeverityLevel,
            diagnosticFixMap: [],
            diagnosticFixerMap: [],
            fixAllScope: FixAllScope.Project,
            CreateProjectFilter(),
            fileSystemFilter: null);

        await command.ExecuteAsync(CurrentProject);
    }

    private Document AddValidDocument(string name, string source)
    {
        return AddDocument(name, Encoding.UTF8.GetBytes(_validComment + source), Encoding.UTF8);
    }

    private Document AddInvalidDocument(string name, string source)
    {
        return AddDocument(name, Encoding.Latin1.GetBytes(InvalidComment + source), Encoding.UTF8);
    }

    private Document AddDocument(string name, byte[] bytes, Encoding encoding)
    {
        string path = Path.Combine(_directory.FullName, name);
        File.WriteAllBytes(path, bytes);

        return _workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(_project.Id),
            name,
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(bytes, bytes.Length, encoding), VersionStamp.Create())),
            filePath: path));
    }

    private async Task<bool> IsChangedAsync(Document document)
    {
        return await GetCurrentTextAsync(document) != (await document.GetTextAsync()).ToString();
    }

    private async Task<string> GetCurrentTextAsync(Document document)
    {
        return (await _workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync()).ToString();
    }
}
