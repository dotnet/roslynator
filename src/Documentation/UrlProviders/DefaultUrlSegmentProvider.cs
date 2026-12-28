// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Roslynator.Documentation;

internal class DefaultUrlSegmentProvider : UrlSegmentProvider
{
    internal static DefaultUrlSegmentProvider Hierarchical { get; } = new(FilesLayout.Hierarchical);

    public DefaultUrlSegmentProvider(
        FilesLayout filesLayout,
        IEnumerable<INamespaceSymbol> commonNamespaces = null)
    {
        FilesLayout = filesLayout;
        CommonNamespaces = commonNamespaces?.ToImmutableHashSet(MetadataNameEqualityComparer<INamespaceSymbol>.Instance)
            ?? ImmutableHashSet<INamespaceSymbol>.Empty;
    }

    public FilesLayout FilesLayout { get; }

    public ImmutableHashSet<INamespaceSymbol> CommonNamespaces { get; }

    public override ImmutableArray<string> GetSegments(ISymbol symbol)
    {
        // extension block does not have its own file
        if (symbol.IsExtensionBlock())
            symbol = symbol.ContainingType;

        if (symbol is INamespaceSymbol namespaceSymbol)
        {
            if (!DocumentationUtility.ShouldGenerateNamespaceFile(namespaceSymbol, CommonNamespaces))
                return ImmutableArray<string>.Empty;

            if (namespaceSymbol.IsGlobalNamespace)
                return ImmutableArray.Create(WellKnownNames.GlobalNamespaceName);
        }

        // all names are joined into a single segment, e.g. 'N.C.M' instead of 'N/C/M'
        bool isSingleSegment = FilesLayout == FilesLayout.FlatNamespaces && CommonNamespaces.Count == 0;

        ImmutableArray<string>.Builder builder = ImmutableArray.CreateBuilder<string>();

        if (symbol.Kind != SymbolKind.Namespace)
            builder.Add(GetName(symbol, isSingleSegment));

        INamedTypeSymbol containingType = symbol.GetContainingTypeOutsideExtensionBlock();

        while (containingType is not null)
        {
            builder.Add(GetName(containingType, isSingleSegment));

            containingType = containingType.ContainingType;
        }

        namespaceSymbol = (symbol as INamespaceSymbol) ?? symbol.ContainingNamespace;

        Debug.Assert(namespaceSymbol is not null, symbol.ToDisplayString(SymbolDisplayFormats.Test));

        if (namespaceSymbol is not null)
        {
            if (namespaceSymbol.IsGlobalNamespace)
            {
                if (symbol.Kind != SymbolKind.Namespace
                    && !isSingleSegment)
                {
                    builder.Add(WellKnownNames.GlobalNamespaceName);
                }
            }
            else if (isSingleSegment)
            {
                builder.Add(namespaceSymbol.ToDisplayString(TypeSymbolDisplayFormats.Name_ContainingTypes_Namespaces));
            }
            else if (FilesLayout == FilesLayout.Hierarchical)
            {
                do
                {
                    if (CommonNamespaces.Contains(namespaceSymbol))
                    {
                        builder.Add(namespaceSymbol.ToDisplayString(TypeSymbolDisplayFormats.Name_ContainingTypes_Namespaces));
                        break;
                    }
                    else
                    {
                        builder.Add(namespaceSymbol.Name);

                        namespaceSymbol = namespaceSymbol.ContainingNamespace;
                    }
                }
                while (namespaceSymbol?.IsGlobalNamespace == false);
            }
            else if (FilesLayout == FilesLayout.FlatNamespaces)
            {
                var sb = new StringBuilder();

                do
                {
                    if (CommonNamespaces.Contains(namespaceSymbol))
                    {
                        if (sb.Length > 0)
                            builder.Add(sb.ToString());

                        builder.Add(namespaceSymbol.ToDisplayString(TypeSymbolDisplayFormats.Name_ContainingTypes_Namespaces));
                        break;
                    }
                    else
                    {
                        if (sb.Length > 0)
                            sb.Append('.');

                        sb.Append(namespaceSymbol.Name);

                        namespaceSymbol = namespaceSymbol.ContainingNamespace;
                    }
                }
                while (namespaceSymbol?.IsGlobalNamespace == false);
            }
            else
            {
                throw new InvalidOperationException($"Unknown enum value '{FilesLayout}'.");
            }
        }

        builder.Reverse();

        if (isSingleSegment)
            return ImmutableArray.Create(string.Join(".", builder));

        return builder.ToImmutableArray();
    }

    private static string GetName(ISymbol symbol, bool isSingleSegment)
    {
        if (symbol is INamedTypeSymbol { Arity: > 0 } typeSymbol)
            return typeSymbol.Name + "-" + typeSymbol.Arity.ToString(CultureInfo.InvariantCulture);

        if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor })
            return (isSingleSegment) ? symbol.ContainingType.Name : WellKnownNames.ConstructorName;

        string name = symbol.Name;

        // name of an explicit implementation contains name of the interface, e.g. 'N.I<System.Int32>.M'
        int index = name.LastIndexOf('.');

        if (symbol is IPropertySymbol { IsIndexer: true, Language: LanguageNames.CSharp })
            name = name.Substring(0, index + 1) + ((isSingleSegment && index == -1) ? "this" : "Item");

        return (index >= 0) ? Regex.Replace(name, @"\W", "-") : name;
    }
}
