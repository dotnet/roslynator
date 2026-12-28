// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Roslynator.CSharp.SyntaxWalkers;

namespace Roslynator.CSharp.Analysis.MarkLocalVariableAsConst;

internal class MarkLocalVariableAsConstWalker : AssignedExpressionWalker
{
    public MarkLocalVariableAsConstWalker(SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        SemanticModel = semanticModel;
        CancellationToken = cancellationToken;
    }

    public Dictionary<string, ILocalSymbol> Identifiers { get; } = [];

    public SemanticModel SemanticModel { get; }

    public CancellationToken CancellationToken { get; }

    public bool Result { get; private set; }

    protected override bool ShouldVisit => !Result;

    public override void VisitAssignedExpression(ExpressionSyntax expression)
    {
        if (IsLocalReference(expression)
            || IsMemberOfValueTypeLocal(expression))
        {
            Result = true;
        }
    }

    public override void VisitArgument(ArgumentSyntax node)
    {
        if (node.RefKindKeyword.IsKind(SyntaxKind.InKeyword)
            && IsLocalReference(node.Expression))
        {
            Result = true;
        }

        base.VisitArgument(node);
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        if (node.IsParentKind(SyntaxKind.SimpleMemberAccessExpression, SyntaxKind.AddressOfExpression)
            && IsLocalReference(node))
        {
            if (node.IsParentKind(SyntaxKind.SimpleMemberAccessExpression))
            {
                ISymbol symbol = SemanticModel.GetSymbol(node.Parent, CancellationToken);

                if (GetReceiverParameter(symbol)?.IsRefOrOut() == true)
                    Result = true;
            }
            else if (node.IsParentKind(SyntaxKind.AddressOfExpression))
            {
                Result = true;
            }
        }

        base.VisitIdentifierName(node);
    }

    private static IParameterSymbol GetReceiverParameter(ISymbol symbol)
    {
#if ROSLYN_5_0
        if (symbol?.ContainingType?.TypeKind == TypeKind.Extension)
            return symbol.ContainingType.ExtensionParameter;
#endif
        return (symbol as IMethodSymbol)?.ReducedFrom?.Parameters.FirstOrDefault();
    }

    // Extension property can be assigned through a variable of a value type but not through a constant (CS0131).
    private bool IsMemberOfValueTypeLocal(ExpressionSyntax expression)
    {
        return expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax identifierName }
            && IsLocalReference(identifierName)
            && Identifiers[identifierName.Identifier.ValueText].Type.IsValueType;
    }

    private bool IsLocalReference(SyntaxNode node)
    {
        return node is IdentifierNameSyntax identifierName
            && IsLocalReference(identifierName);
    }

    private bool IsLocalReference(IdentifierNameSyntax identifierName)
    {
        return Identifiers.TryGetValue(identifierName.Identifier.ValueText, out ILocalSymbol symbol)
            && SymbolEqualityComparer.Default.Equals(symbol, SemanticModel.GetSymbol(identifierName, CancellationToken));
    }
}
