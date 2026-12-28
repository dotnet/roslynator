// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Roslynator.FindSymbols;
using Xunit;

namespace Roslynator.CommandLine.Tests;

/// <summary>
/// F# project has no compilation so it cannot be searched for references.
/// </summary>
public sealed class FindSymbolUnsearchableProjectTests : IDisposable
{
    private const string PublicSource = "public class C { }";
    private const string InternalSource = "internal class C { }";

    private readonly AdhocWorkspace _workspace = new();

    public void Dispose()
    {
        _workspace.Dispose();
    }

    [Theory]
    [InlineData(PublicSource)]
    [InlineData("public class C { static void Main() { } public void M() { } }")]
    [InlineData("public class C { static void Main() { } protected void M() { } }")]
    [InlineData("public class C { static void Main() { } protected internal void M() { } }")]
    public async Task Remove_VisibleOutsideAssembly_NotRemoved(string source)
    {
        Document document = AddCSharpProject("A", source);
        AddFSharpProject("F", document.Project.Id);

        string output = await FindUnusedSymbolsAsync(remove: true);

        Assert.Equal(source, await GetCurrentTextAsync(document));
        Assert.Contains("1 symbol not removed because references from project 'F' (F#) cannot be searched", output);
    }

    [Theory]
    [InlineData(InternalSource)]
    [InlineData("public class C { static void Main() { } private void M() { } }")]
    [InlineData("public class C { static void Main() { } internal void M() { } }")]
    [InlineData("internal class C { static void Main() { } public void M() { } }")]
    public async Task Remove_NotVisibleOutsideAssembly_Removed(string source)
    {
        Document document = AddCSharpProject("A", source);
        AddFSharpProject("F", document.Project.Id);

        string output = await FindUnusedSymbolsAsync(remove: true);

        Assert.NotEqual(source, await GetCurrentTextAsync(document));
        Assert.DoesNotContain("cannot be searched", output);
    }

    [Fact]
    public async Task Remove_TransitiveReference_NotRemoved()
    {
        Document document = AddCSharpProject("A", PublicSource);
        Document intermediate = AddCSharpProject("B", "internal class D { }", projectReference: document.Project.Id);
        AddFSharpProject("F", intermediate.Project.Id);

        await FindUnusedSymbolsAsync(remove: true);

        Assert.Equal(PublicSource, await GetCurrentTextAsync(document));
    }

    [Fact]
    public async Task Remove_NotReferencedFromUnsearchableProject_Removed()
    {
        Document document = AddCSharpProject("A", PublicSource);
        Document other = AddCSharpProject("B", PublicSource);
        AddFSharpProject("F", other.Project.Id);

        await FindUnusedSymbolsAsync(remove: true);

        Assert.DoesNotContain("class C", await GetCurrentTextAsync(document));
        Assert.Equal(PublicSource, await GetCurrentTextAsync(other));
    }

    // Project with multiple target frameworks is loaded as multiple projects that share files.
    [Fact]
    public async Task Remove_FileSharedWithReferencedProject_NotRemoved()
    {
        Document document = AddCSharpProject("A(net8.0)", PublicSource, filePath: "A.cs");
        Document linkedDocument = AddCSharpProject("A(net10.0)", PublicSource, filePath: "A.cs");
        AddFSharpProject("F", linkedDocument.Project.Id);

        await FindUnusedSymbolsAsync(remove: true);

        Assert.Equal(PublicSource, await GetCurrentTextAsync(document));
        Assert.Equal(PublicSource, await GetCurrentTextAsync(linkedDocument));
    }

    [Theory]
    [InlineData("F", null)]
    [InlineData("F, PublicKey=002400000480000094", null)]
    [InlineData("Custom.F", "bin/Custom.F.dll")]
    public async Task Remove_InternalsVisibleToUnsearchableProject_NotRemoved(string assemblyName, string outputFilePath)
    {
        string source = GetInternalsVisibleToSource(assemblyName);
        Document document = AddCSharpProject("A", source);
        AddFSharpProject("F", document.Project.Id, outputFilePath);

        await FindUnusedSymbolsAsync(remove: true);

        Assert.Equal(source, await GetCurrentTextAsync(document));
    }

    [Fact]
    public async Task Remove_InternalsVisibleToOtherProject_Removed()
    {
        Document document = AddCSharpProject("A", GetInternalsVisibleToSource("A.Tests"));
        AddFSharpProject("F", document.Project.Id);

        await FindUnusedSymbolsAsync(remove: true);

        Assert.DoesNotContain("class C", await GetCurrentTextAsync(document));
    }

    [Fact]
    public async Task NoRemove_VisibleOutsideAssembly_Warning()
    {
        Document document = AddCSharpProject("A", PublicSource);
        AddFSharpProject("F", document.Project.Id);

        string output = await FindUnusedSymbolsAsync(remove: false);

        Assert.Equal(PublicSource, await GetCurrentTextAsync(document));
        Assert.Contains("1 symbol may be used because references from project 'F' (F#) cannot be searched", output);
        Assert.Contains("1 symbol found", output);
    }

    [Fact]
    public async Task NoUnused_NoWarning()
    {
        Document document = AddCSharpProject("A", PublicSource);
        AddFSharpProject("F", document.Project.Id);

        string output = await FindUnusedSymbolsAsync(remove: false, unused: false);

        Assert.DoesNotContain("cannot be searched", output);
        Assert.Contains("1 symbol found", output);
    }

    private static string GetInternalsVisibleToSource(string assemblyName)
    {
        return $"[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"{assemblyName}\")] {InternalSource}";
    }

    private Document AddCSharpProject(string name, string source, string filePath = null, ProjectId projectReference = null)
    {
        Project project = AddProject(name, LanguageNames.CSharp, projectReference);

        return _workspace.AddDocument(DocumentInfo.Create(
            DocumentId.CreateNewId(project.Id),
            "Test.cs",
            loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
            filePath: filePath));
    }

    private void AddFSharpProject(string name, ProjectId projectReference, string outputFilePath = null)
    {
        Project project = AddProject(name, LanguageNames.FSharp, projectReference, outputFilePath);

        Assert.False(project.SupportsCompilation);
    }

    private Project AddProject(string name, string language, ProjectId projectReference, string outputFilePath = null)
    {
        return _workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            name,
            name,
            language,
            outputFilePath: outputFilePath,
            compilationOptions: (language == LanguageNames.CSharp) ? new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary) : null,
            projectReferences: (projectReference is not null) ? [new ProjectReference(projectReference)] : [],
            metadataReferences: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]));
    }

    private async Task<string> GetCurrentTextAsync(Document document)
    {
        SourceText text = await _workspace.CurrentSolution.GetDocument(document.Id).GetTextAsync();

        return text.ToString();
    }

    private async Task<string> FindUnusedSymbolsAsync(bool remove, bool unused = true)
    {
        var command = new FindSymbolCommand(
            new FindSymbolCommandLineOptions() { Remove = remove, Unused = unused },
            new SymbolFinderOptions(unused: unused),
            projectFilter: new ProjectFilter(null, null, null, null, null),
            fileSystemFilter: null);

        await using var stringWriter = new StringWriter();

        TextWriterWithVerbosity originalOut = Logger.Out;

        try
        {
            // Other tests can write to the logger at the same time.
            Logger.Out = new TextWriterWithVerbosity(TextWriter.Synchronized(stringWriter)) { Verbosity = Verbosity.Minimal };

            CommandResult result = await command.ExecuteAsync(_workspace.CurrentSolution);

            Assert.Equal(CommandStatus.Success, result.Status);
        }
        finally
        {
            Logger.Out = originalOut;
        }

        return stringWriter.ToString();
    }
}
