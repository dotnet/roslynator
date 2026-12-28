// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Roslynator.CSharp.SyntaxWalkers;

namespace Roslynator.CSharp.Analysis.MakeMemberReadOnly;

internal class MakeMemberReadOnlyWalker : AssignedExpressionWalker
{
    private int _classOrStructDepth;
    private int _localFunctionDepth;
    private int _anonymousFunctionDepth;
    private bool _isInInstanceConstructor;
    private bool _isInStaticConstructor;

    public MakeMemberReadOnlyWalker(SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        SemanticModel = semanticModel;
        CancellationToken = cancellationToken;
    }

    public SemanticModel SemanticModel { get; }

    public CancellationToken CancellationToken { get; }

    public Dictionary<string, (SyntaxNode, ISymbol)> Symbols { get; } = [];

    public override void VisitAssignedExpression(ExpressionSyntax expression)
    {
        SyntaxKind kind = expression.Kind();

        if (kind == SyntaxKind.SuppressNullableWarningExpression)
        {
            var postfixUnaryExpression = (PostfixUnaryExpressionSyntax)expression;
            expression = postfixUnaryExpression.Operand;
            kind = expression.Kind();
        }

        if (kind == SyntaxKind.IdentifierName)
        {
            AnalyzeAssigned((IdentifierNameSyntax)expression);
        }
        else if (kind == SyntaxKind.SimpleMemberAccessExpression)
        {
            var memberAccessExpression = (MemberAccessExpressionSyntax)expression;

            if (memberAccessExpression.Name is IdentifierNameSyntax identifierName)
            {
                AnalyzeAssigned(identifierName, isInInstanceConstructor: memberAccessExpression.Expression.IsKind(SyntaxKind.ThisExpression));
                AnalyzeReceiver(memberAccessExpression, isAssigned: true);
            }
        }
        else if (kind == SyntaxKind.MemberBindingExpression)
        {
            // x?.P = value
            var memberBindingExpression = (MemberBindingExpressionSyntax)expression;

            if (memberBindingExpression.Name is IdentifierNameSyntax identifierName)
            {
                AnalyzeAssigned(identifierName, isInInstanceConstructor: false);
            }
        }
    }

    private void AnalyzeAssigned(IdentifierNameSyntax identifierName, bool isInInstanceConstructor = true)
    {
        if (Symbols.TryGetValue(identifierName.Identifier.ValueText, out (SyntaxNode node, ISymbol symbol) nodeAndSymbol))
        {
            ISymbol symbol = nodeAndSymbol.symbol;

            if (_localFunctionDepth == 0
                && _anonymousFunctionDepth == 0
                && ((symbol.IsStatic) ? _isInStaticConstructor : isInInstanceConstructor && _isInInstanceConstructor))
            {
                return;
            }

            ISymbol symbol2 = SemanticModel.GetSymbol(identifierName, CancellationToken)?.OriginalDefinition;

            if (SymbolEqualityComparer.Default.Equals(symbol, symbol2))
                Symbols.Remove(symbol.Name);
        }
    }

    public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
    {
        if (_classOrStructDepth == 0)
        {
            if (node.Modifiers.Contains(SyntaxKind.StaticKeyword))
            {
                _isInStaticConstructor = true;
            }
            else
            {
                _isInInstanceConstructor = true;
            }
        }

        base.VisitConstructorDeclaration(node);

        _isInInstanceConstructor = false;
        _isInStaticConstructor = false;
    }

    public override void VisitRefExpression(RefExpressionSyntax node)
    {
        ExpressionSyntax expression = node.Expression;

        if (expression is not null)
        {
            VisitAssignedExpression(expression);
        }

        base.VisitRefExpression(node);
    }

    public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
    {
        if (node.IsKind(SyntaxKind.SimpleMemberAccessExpression))
            AnalyzeReceiver(node);

        base.VisitMemberAccessExpression(node);
    }

    private void AnalyzeReceiver(MemberAccessExpressionSyntax memberAccess, bool isAssigned = false)
    {
        ExpressionSyntax receiver = memberAccess.Expression.WalkDownParentheses();

        SimpleNameSyntax name = receiver switch
        {
            IdentifierNameSyntax identifierName => identifierName,
            MemberAccessExpressionSyntax memberAccessExpression => memberAccessExpression.Name,
            MemberBindingExpressionSyntax memberBindingExpression => memberBindingExpression.Name,
            _ => null,
        };

        // check name first to avoid unnecessary use of semantic model
        if (name is not IdentifierNameSyntax receiverName
            || !Symbols.ContainsKey(receiverName.Identifier.ValueText)
            || !RequiresWritableReceiver(SemanticModel.GetSymbol(memberAccess, CancellationToken), isAssigned))
        {
            return;
        }

        VisitAssignedExpression(receiver);
    }

    private static bool RequiresWritableReceiver(ISymbol symbol, bool isAssigned)
    {
        if (symbol is IMethodSymbol { ReducedFrom: IMethodSymbol reducedFrom })
            return reducedFrom.Parameters[0].RefKind == RefKind.Ref;

#if ROSLYN_5_0
        if (symbol?.IsStatic == false
            && symbol.ContainingType is { TypeKind: TypeKind.Extension, ExtensionParameter: IParameterSymbol parameter })
        {
            // property of a value type cannot be assigned on a read-only field even if the receiver is not passed by 'ref'
            return parameter.RefKind == RefKind.Ref
                || (isAssigned && !parameter.Type.IsReferenceType);
        }
#endif

        return false;
    }

    public override void VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        _localFunctionDepth++;
        base.VisitLocalFunctionStatement(node);
        _localFunctionDepth--;
    }

    public override void VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node)
    {
        _anonymousFunctionDepth++;
        base.VisitSimpleLambdaExpression(node);
        _anonymousFunctionDepth--;
    }

    public override void VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node)
    {
        _anonymousFunctionDepth++;
        base.VisitParenthesizedLambdaExpression(node);
        _anonymousFunctionDepth--;
    }

    public override void VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node)
    {
        _anonymousFunctionDepth++;
        base.VisitAnonymousMethodExpression(node);
        _anonymousFunctionDepth--;
    }

    public override void VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        _classOrStructDepth++;
        base.VisitClassDeclaration(node);
        _classOrStructDepth--;
    }

    public override void VisitStructDeclaration(StructDeclarationSyntax node)
    {
        _classOrStructDepth++;
        base.VisitStructDeclaration(node);
        _classOrStructDepth--;
    }
}
