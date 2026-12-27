// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Roslynator.CSharp.Analysis.ReduceIfNesting;

internal static class IfStatementLocalVariableAnalysis
{
    public static bool DoDeclaredVariablesOverlapWithOuterScope(
        IfStatementSyntax ifStatement,
        SemanticModel semanticModel
    )
    {
        ImmutableArray<ISymbol> ifVariablesDeclared = semanticModel.AnalyzeDataFlow(ifStatement)!
            .VariablesDeclared;

        if (ifVariablesDeclared.IsEmpty)
            return false;

        // The scope of a variable declared directly in a switch section is the whole switch block.
        if (ifStatement.Parent is SwitchSectionSyntax { Parent: SwitchStatementSyntax switchStatement })
        {
            foreach (ISymbol switchVariable in semanticModel.AnalyzeDataFlow(switchStatement)!.VariablesDeclared)
            {
                foreach (ISymbol ifVariable in ifVariablesDeclared)
                {
                    if (ifVariable.Name == switchVariable.Name
                        && !ifVariablesDeclared.Contains(switchVariable, SymbolEqualityComparer.Default))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        foreach (StatementSyntax statement in SyntaxInfo.StatementListInfo(ifStatement).Statements)
        {
            if (statement == ifStatement)
                continue;

            foreach (ISymbol parentVariable in semanticModel.AnalyzeDataFlow(statement)!.VariablesDeclared)
            {
                foreach (ISymbol ifVariable in ifVariablesDeclared)
                {
                    if (ifVariable.Name == parentVariable.Name)
                        return true;
                }
            }
        }

        return false;
    }
}
