// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Roslynator.CSharp.Analysis.RemoveRedundantStatement;

internal sealed class RemoveRedundantContinueStatementAnalysis : RemoveRedundantStatementAnalysis<ContinueStatementSyntax>
{
    public static RemoveRedundantContinueStatementAnalysis Instance { get; } = new();

    private RemoveRedundantContinueStatementAnalysis()
    {
    }

    public override bool IsFixable(ContinueStatementSyntax statement)
    {
        // 'continue' with a label (C# 15) can target an outer loop. The label is not available in the version of Roslyn
        // this project is compiled against, so check that the keyword is immediately followed by the semicolon.
        return statement.ContinueKeyword.GetNextToken().IsKind(SyntaxKind.SemicolonToken)
            && base.IsFixable(statement);
    }

    protected override bool IsFixable(StatementSyntax statement, StatementSyntax containingStatement, BlockSyntax block, SyntaxKind parentKind)
    {
        return CSharpFacts.IsIterationStatement(parentKind);
    }
}
