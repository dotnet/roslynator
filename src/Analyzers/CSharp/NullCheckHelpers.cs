// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Roslynator.CSharp.Syntax;

namespace Roslynator.CSharp;

internal static class NullCheckHelpers
{
    /// <summary>
    /// Determines whether a null check gives the same result as '?.' and '??', which never call an overloaded operator.
    /// </summary>
    public static bool IsBuiltInNullCheck(
        in NullCheckExpressionInfo nullCheck,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (nullCheck.NullCheckExpression is not BinaryExpressionSyntax comparison)
            return true;

        ITypeSymbol typeSymbol = semanticModel.GetTypeSymbol(nullCheck.Expression, cancellationToken);

        return typeSymbol is not null
            && typeSymbol.TypeKind != TypeKind.Dynamic
            && semanticModel.GetSymbol(comparison, cancellationToken) is IMethodSymbol operatorSymbol
            && (operatorSymbol.MethodKind == MethodKind.BuiltinOperator
#if ROSLYN_4_0
                // A record can declare other overloads, such as '==(R, string)' or '==(R<T>, R<string>)', and these can be selected for 'x != null'
                || (operatorSymbol.ContainingType is { IsRecord: true, IsReferenceType: true }
                    && operatorSymbol.OriginalDefinition.Parameters.All(f => SymbolEqualityComparer.Default.Equals(f.Type, f.ContainingType)))
#endif
                || IsLifted(operatorSymbol))
            && !semanticModel.GetConversion(comparison.Left, cancellationToken).IsUserDefined
            && !semanticModel.GetConversion(comparison.Right, cancellationToken).IsUserDefined;

        // A lifted operator is not called when an operand is null, so 'x != null' is the same as 'x.HasValue'
        bool IsLifted(IMethodSymbol operatorSymbol)
        {
            return typeSymbol.IsNullableType()
                && operatorSymbol.Parameters.All(f => f.Type.IsValueType && !f.Type.IsNullableType());
        }
    }
}
