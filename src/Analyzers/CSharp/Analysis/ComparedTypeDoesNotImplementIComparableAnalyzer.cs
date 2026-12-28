// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator.CSharp.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ComparedTypeDoesNotImplementIComparableAnalyzer : BaseDiagnosticAnalyzer
{
    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.ComparedTypeDoesNotImplementIComparable);

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterSyntaxNodeAction(f => AnalyzeInvocationExpression(f), SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocationExpression(SyntaxNodeAnalysisContext context)
    {
        var invocationExpression = (InvocationExpressionSyntax)context.Node;

        SimpleNameSyntax name = GetName(invocationExpression.Expression);

        if (name is null)
            return;

        switch (name.Identifier.ValueText)
        {
            case "Min":
            case "Max":
            case "MinBy":
            case "MaxBy":
            case "Order":
            case "OrderDescending":
            case "OrderBy":
            case "OrderByDescending":
            case "ThenBy":
            case "ThenByDescending":
                break;
            default:
                return;
        }

        IMethodSymbol methodSymbol = context.SemanticModel.GetMethodSymbol(invocationExpression, context.CancellationToken);

        if (methodSymbol?.ContainingType?.HasMetadataName(MetadataNames.System_Linq_Enumerable) != true)
            return;

        ITypeSymbol comparedType = GetComparedType(methodSymbol);

        if (comparedType is null)
            return;

        if (IsComparableOrUnknown(comparedType))
            return;

        if (invocationExpression.IsInExpressionTree(context.SemanticModel, context.CancellationToken))
            return;

        DiagnosticHelpers.ReportDiagnostic(
            context,
            DiagnosticRules.ComparedTypeDoesNotImplementIComparable,
            name,
            SymbolDisplay.ToMinimalDisplayString(comparedType, context.SemanticModel, name.SpanStart, SymbolDisplayFormats.DisplayName));
    }

    private static SimpleNameSyntax GetName(ExpressionSyntax expression)
    {
        switch (expression.Kind())
        {
            case SyntaxKind.SimpleMemberAccessExpression:
                return ((MemberAccessExpressionSyntax)expression).Name;
            case SyntaxKind.MemberBindingExpression:
                return ((MemberBindingExpressionSyntax)expression).Name;
            case SyntaxKind.IdentifierName:
            case SyntaxKind.GenericName:
                return (SimpleNameSyntax)expression;
            default:
                return null;
        }
    }

    private static ITypeSymbol GetComparedType(IMethodSymbol methodSymbol)
    {
        ITypeSymbol selectorResultType = null;

        foreach (IParameterSymbol parameter in methodSymbol.Parameters)
        {
            ITypeSymbol parameterType = parameter.Type;

            if (parameterType.OriginalDefinition.HasMetadataName(MetadataNames.System_Collections_Generic_IComparer_T))
                return null;

            if (parameterType is INamedTypeSymbol namedType
                && namedType.OriginalDefinition.HasMetadataName(MetadataNames.System_Func_T2))
            {
                selectorResultType = namedType.TypeArguments[1];
            }
        }

        if (selectorResultType is not null)
            return selectorResultType;

        ImmutableArray<ITypeSymbol> typeArguments = methodSymbol.TypeArguments;

        if (typeArguments.Length == 1)
            return typeArguments[0];

        return null;
    }

    private static bool IsComparableOrUnknown(ITypeSymbol typeSymbol)
    {
        if (typeSymbol.IsNullableType())
            typeSymbol = ((INamedTypeSymbol)typeSymbol).TypeArguments[0];

        switch (typeSymbol.TypeKind)
        {
            case TypeKind.Error:
            case TypeKind.Dynamic:
            case TypeKind.Interface:
            case TypeKind.TypeParameter:
                return true;
            case TypeKind.Class:
            {
                if (typeSymbol.IsAbstract
                    || typeSymbol.SpecialType == SpecialType.System_Object)
                {
                    return true;
                }

                break;
            }
        }

        foreach (INamedTypeSymbol interfaceSymbol in typeSymbol.AllInterfaces)
        {
            if (interfaceSymbol.HasMetadataName(MetadataNames.System_IComparable)
                || interfaceSymbol.OriginalDefinition.HasMetadataName(MetadataNames.System_IComparable_T))
            {
                return true;
            }
        }

        return false;
    }
}
