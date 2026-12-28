// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp;

namespace Roslynator.Documentation;

/// <summary>
/// Contains methods that modify display parts of C# 14 extension blocks and their members.
/// </summary>
internal static class ExtensionBlockDisplay
{
    /// <summary>
    /// Returns display parts of the extension block without its containing type, e.g. <c>extension(string s)</c>.
    /// Name of the parameter is included only if the format includes it.
    /// </summary>
    public static ImmutableArray<SymbolDisplayPart> GetExtensionBlockDisplayParts(
        this INamedTypeSymbol extensionBlock,
        SymbolDisplayFormat format,
        ImmutableArray<SymbolDisplayPart> parameterAttributes = default)
    {
        ImmutableArray<SymbolDisplayPart> parts = extensionBlock.ToDisplayParts(format);

        (int start, int openParen, int closeParen) = FindExtensionBlock(parts);

        ImmutableArray<SymbolDisplayPart>.Builder builder = ImmutableArray.CreateBuilder<SymbolDisplayPart>();

        for (int i = start; i <= openParen; i++)
            builder.Add(parts[i]);

        if (!parameterAttributes.IsDefaultOrEmpty)
        {
            builder.AddRange(parameterAttributes);
            builder.Add(SymbolDisplayPartFactory.Space());
        }

        if ((format.ParameterOptions & SymbolDisplayParameterOptions.IncludeName) != 0
            && extensionBlock.ExtensionParameter.Name.Length > 0)
        {
            // display parts of the block contain only type of the parameter
            builder.AddRange(extensionBlock.ExtensionParameter.ToDisplayParts(format));
        }
        else
        {
            for (int i = openParen + 1; i < closeParen; i++)
                builder.Add(parts[i]);
        }

        for (int i = closeParen; i < parts.Length; i++)
            builder.Add(parts[i]);

        return builder.ToImmutableArray();
    }

    /// <summary>
    /// Removes the extension block from display parts of its member, e.g. <c>E.extension(string).Length</c> is changed to <c>E.Length</c>.
    /// </summary>
    public static ImmutableArray<SymbolDisplayPart> RemoveExtensionBlock(this ImmutableArray<SymbolDisplayPart> parts)
    {
        (int start, _, int closeParen) = FindExtensionBlock(parts);

        if (start == -1)
            return parts;

        // remove also the dot that follows the block
        return parts.RemoveRange(start, closeParen - start + 2);
    }

    private static (int start, int openParen, int closeParen) FindExtensionBlock(ImmutableArray<SymbolDisplayPart> parts)
    {
        int start = 0;

        while (start < parts.Length
            && !parts[start].IsKeyword("extension"))
        {
            start++;
        }

        if (start == parts.Length)
            return (-1, -1, -1);

        int openParen = start + 1;

        // skip type parameters
        while (!parts[openParen].IsPunctuation("("))
            openParen++;

        int closeParen = openParen + 1;
        int depth = 1;

        while (true)
        {
            // type of the parameter can be a tuple
            if (parts[closeParen].IsPunctuation("("))
            {
                depth++;
            }
            else if (parts[closeParen].IsPunctuation(")"))
            {
                depth--;

                if (depth == 0)
                    return (start, openParen, closeParen);
            }

            closeParen++;
        }
    }
}
