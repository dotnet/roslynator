// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator.CSharp;

internal static class CommonCSharpExtensions
{
    public static bool SupportsCollectionExpression(this CSharpCompilation compilation)
    {
        return (int)compilation.LanguageVersion >= 1200;
    }

    /// <summary>
    /// Determines if the analyzed node is part of a documentation comment that is also analyzed with the containing type as a containing symbol.
    /// </summary>
    /// <remarks>
    /// The compiler executes syntax node actions for a type declaration with a primary constructor twice: for the type and for the constructor.
    /// It divides the nodes of the declaration between these two symbols but it does not do that for structured trivia
    /// whose token belongs directly to the type declaration or to its base list.
    /// Trivia inside a parameter list or inside arguments of a base type is analyzed only for the constructor.
    /// </remarks>
    public static bool IsDocumentationCommentAnalyzedWithContainingType(this SyntaxNodeAnalysisContext context)
    {
        if (context.ContainingSymbol is not IMethodSymbol { MethodKind: MethodKind.Constructor })
            return false;

        // A token of an ordinary constructor is never a direct child of a type declaration.
        return context.Node.FirstAncestorOrSelf<DocumentationCommentTriviaSyntax>(ascendOutOfTrivia: false)?
            .ParentTrivia
            .Token
            .Parent is TypeDeclarationSyntax or BaseListSyntax;
    }
}
