// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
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
    /// Returns extension blocks with their members that match the filter. Blocks without such member are omitted.
    /// Blocks with the same declaration are returned as a single block that contains members of all of them.
    /// </summary>
    public static IEnumerable<(INamedTypeSymbol Block, ImmutableArray<ISymbol> Members)> GetExtensionBlocks(
        this INamedTypeSymbol typeSymbol,
        SymbolFilterOptions filter)
    {
        return typeSymbol
            .GetTypeMembers()
            .Where(f => f.IsExtensionBlock() && f.ExtensionParameter is not null) // parameter is null if the block is invalid
            .GroupBy(f => f.MetadataName, StringComparer.Ordinal)
            .Select(g => (Block: g.First(), Members: g.SelectMany(f => f.GetMembers()).Where(f => filter.IsMatch(f)).ToImmutableArray()))
            .Where(f => f.Members.Any());
    }

    /// <summary>
    /// Returns members that match the filter, except types and methods that the compiler generated for members of extension blocks.
    /// </summary>
    public static IEnumerable<ISymbol> GetDeclaredMembers(this INamedTypeSymbol typeSymbol, SymbolFilterOptions filter)
    {
        ImmutableHashSet<ISymbol> extensionImplementationMethods = typeSymbol.GetExtensionImplementationMethods();

        return typeSymbol
            .GetMembers()
            .Where(f => !f.IsKind(SymbolKind.NamedType)
                && filter.IsMatch(f)
                && !extensionImplementationMethods.Contains(f));
    }

    /// <summary>
    /// Returns static methods that the compiler generated for members of extension blocks, e.g. <c>get_Length(string s)</c>.
    /// These methods are not marked as implicitly declared if they come from metadata.
    /// </summary>
    public static ImmutableHashSet<ISymbol> GetExtensionImplementationMethods(this INamedTypeSymbol typeSymbol)
    {
        return typeSymbol
            .GetTypeMembers()
            .Where(f => f.IsExtensionBlock())
            .SelectMany(f => f.GetMembers())
            .OfType<IMethodSymbol>()
            .Select(f => (ISymbol)f.AssociatedExtensionImplementation?.OriginalDefinition)
            .Where(f => f is not null)
            .ToImmutableHashSet(SymbolEqualityComparer.Default);
    }
}
