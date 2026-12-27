// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using static Roslynator.Logger;

namespace Roslynator;

internal static class DocumentEncoding
{
    // Bytes that cannot be decoded are replaced with this character when a file is loaded.
    private const char ReplacementCharacter = (char)0xFFFD;

    private static readonly HashSet<string> _reportedPaths = new(StringComparer.Ordinal);

    /// <summary>
    /// Determines whether saving any document changed in the new solution would corrupt its content and writes a warning for each such document.
    /// </summary>
    public static async Task<bool> VerifyChangedDocumentsAsync(
        Solution solution,
        Solution newSolution,
        CancellationToken cancellationToken = default)
    {
        var success = true;

        foreach (DocumentId documentId in newSolution
            .GetChanges(solution)
            .GetProjectChanges()
            .SelectMany(f => f.GetChangedDocuments()))
        {
            if (!await VerifyDocumentAsync(solution.GetDocument(documentId)!, cancellationToken).ConfigureAwait(false))
                success = false;
        }

        return success;
    }

    /// <summary>
    /// Determines whether a document can be saved without corrupting its content and writes a warning if it cannot.
    /// </summary>
    public static async Task<bool> VerifyDocumentAsync(Document document, CancellationToken cancellationToken = default)
    {
        string? filePath = document.FilePath;

        if (filePath is null)
            return true;

        SourceText text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);

        if (text.Encoding is null
            || !ContainsReplacementCharacter(text)
            || !File.Exists(filePath)
            || CanDecode(File.ReadAllBytes(filePath), text.Encoding))
        {
            return true;
        }

        lock (_reportedPaths)
        {
            if (_reportedPaths.Add(filePath))
            {
                WriteLine(
                    $"Skip file '{filePath}' because its encoding is not '{text.Encoding.WebName}'. Use option '-p CodePage=<CODE_PAGE>' to specify its encoding.",
                    ConsoleColors.Yellow,
                    Verbosity.Minimal);
            }
        }

        return false;
    }

    private static bool ContainsReplacementCharacter(SourceText text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ReplacementCharacter)
                return true;
        }

        return false;
    }

    // File can legitimately contain replacement character so it is necessary to check its bytes.
    private static bool CanDecode(byte[] bytes, Encoding encoding)
    {
        var strictEncoding = (Encoding)encoding.Clone();
        strictEncoding.DecoderFallback = DecoderFallback.ExceptionFallback;

        try
        {
            strictEncoding.GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
