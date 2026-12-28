// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Roslynator.CSharp;
using Roslynator.FindSymbols;

namespace Roslynator.Documentation;

/// <summary>
/// Contains methods related to C# 14 extension blocks, e.g. <c>extension(string s) { }</c>.
/// </summary>
internal static class ExtensionBlockExtensions
{
    public static bool IsExtensionBlock(this ISymbol symbol)
    {
        return symbol is INamedTypeSymbol { TypeKind: TypeKind.Extension };
    }

    public static bool IsExtensionBlockMember(this ISymbol symbol)
    {
        return symbol.ContainingType?.TypeKind == TypeKind.Extension;
    }

    /// <summary>
    /// Returns containing type of the symbol. If the symbol is declared in an extension block, returns the class that contains the block.
    /// </summary>
    public static INamedTypeSymbol GetContainingTypeOutsideExtensionBlock(this ISymbol symbol)
    {
        INamedTypeSymbol containingType = symbol.ContainingType;

        return (containingType?.TypeKind == TypeKind.Extension)
            ? containingType.ContainingType
            : containingType;
    }

    /// <summary>
    /// Returns extension blocks that contain at least one member that matches the filter. Blocks with the same declaration are returned only once.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> GetExtensionBlocks(this INamedTypeSymbol typeSymbol, SymbolFilterOptions filter)
    {
        if (typeSymbol.TypeKind != TypeKind.Class)
            return ImmutableArray<INamedTypeSymbol>.Empty;

        return typeSymbol
            .GetTypeMembers()
            .Where(f => f.TypeKind == TypeKind.Extension)
            .GroupBy(f => f.MetadataName, StringComparer.Ordinal)
            .Select(f => f.First())
            .Where(f => f.GetExtensionBlockMembers().Any(m => filter.IsMatch(m)))
            .OrderBy(f => f.GetExtensionBlockDisplayParts(DocumentationDisplayFormats.SimpleDeclaration).ToDisplayString(), StringComparer.Ordinal)
            .ThenBy(f => f.ExtensionParameter.Name, StringComparer.Ordinal)
            .ThenBy(f => f.MetadataName, StringComparer.Ordinal);
    }

    /// <summary>
    /// Returns members of the extension block, including members of other blocks with the same declaration.
    /// </summary>
    public static IEnumerable<ISymbol> GetExtensionBlockMembers(this INamedTypeSymbol extensionBlock)
    {
        return extensionBlock
            .ContainingType
            .GetTypeMembers()
            .Where(f => f.TypeKind == TypeKind.Extension
                && string.Equals(f.MetadataName, extensionBlock.MetadataName, StringComparison.Ordinal))
            .SelectMany(f => f.GetMembers());
    }

    /// <summary>
    /// Returns static methods that the compiler generated for members of extension blocks, e.g. <c>get_Length(string s)</c>.
    /// These methods are not marked as implicitly declared if they come from metadata.
    /// </summary>
    public static ImmutableHashSet<ISymbol> GetExtensionImplementationMethods(this INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeKind != TypeKind.Class)
            return ImmutableHashSet<ISymbol>.Empty;

        return typeSymbol
            .GetTypeMembers()
            .Where(f => f.TypeKind == TypeKind.Extension)
            .SelectMany(f => f.GetMembers())
            .OfType<IMethodSymbol>()
            .Select(f => (ISymbol)f.AssociatedExtensionImplementation?.OriginalDefinition)
            .Where(f => f is not null)
            .ToImmutableHashSet(SymbolEqualityComparer.Default);
    }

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
    public static ImmutableArray<SymbolDisplayPart> RemoveExtensionBlock(ImmutableArray<SymbolDisplayPart> parts)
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
