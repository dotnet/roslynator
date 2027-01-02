// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using static Roslynator.CSharp.CSharpFactory;

namespace Roslynator.CSharp.Refactorings;

internal static class ExpandCoalesceExpressionRefactoring
{
    public static async Task ComputeRefactoringAsync(RefactoringContext context, BinaryExpressionSyntax binaryExpression)
    {
        if (!binaryExpression.IsKind(SyntaxKind.CoalesceExpression))
            return;

        if (binaryExpression.Left?.IsMissing != false)
            return;

        if (binaryExpression.Right?.IsMissing != false)
            return;

        SemanticModel semanticModel = await context.GetSemanticModelAsync().ConfigureAwait(false);
        ITypeSymbol originalType = semanticModel.GetTypeInfo(binaryExpression, context.CancellationToken).Type;

        bool unwrapLeft = semanticModel.GetTypeSymbol(binaryExpression.Left, context.CancellationToken).IsNullableType()
            && originalType?.IsValueType == true
            && !originalType.IsNullableType();

        ExpressionSyntax conditionalExpression = CreateConditionalExpression(binaryExpression, unwrapLeft);
        ITypeSymbol replacementType = semanticModel.GetSpeculativeTypeInfo(
            binaryExpression.SpanStart,
            conditionalExpression,
            SpeculativeBindingOption.BindAsExpression).Type;

        if (!SymbolEqualityComparer.Default.Equals(originalType, replacementType))
            return;

        context.RegisterRefactoring(
            "Expand ??",
            ct => context.Document.ReplaceNodeAsync(binaryExpression, conditionalExpression, ct),
            RefactoringDescriptors.ExpandCoalesceExpression);
    }

    private static ExpressionSyntax CreateConditionalExpression(BinaryExpressionSyntax binaryExpression, bool unwrapLeft)
    {
        ExpressionSyntax left = binaryExpression.Left.WithoutTrivia();
        ExpressionSyntax right = binaryExpression.Right.WithoutTrivia();

        ExpressionSyntax expression = left.WalkDownParentheses();

        ExpressionSyntax condition;
        ExpressionSyntax whenTrue;

        if (expression.IsKind(SyntaxKind.AsExpression))
        {
            var asExpression = (BinaryExpressionSyntax)expression;

            condition = IsExpression(
                asExpression.Left,
                Token(SyntaxKind.IsKeyword).WithTriviaFrom(asExpression.OperatorToken),
                asExpression.Right);

            whenTrue = CastExpression((TypeSyntax)asExpression.Right, asExpression.Left.Parenthesize());
        }
        else
        {
            condition = NotEqualsExpression(left, NullLiteralExpression());
            whenTrue = left;
        }

        // The left side is evaluated twice, so 'Value' could throw and could cause warning CS8629.
        if (unwrapLeft)
            whenTrue = SimpleMemberInvocationExpression(whenTrue.Parenthesize(), IdentifierName("GetValueOrDefault"));

        // These parents accept a coalesce expression as is, but a conditional expression only in parentheses.
        bool parenthesize = binaryExpression.IsParentKind(SyntaxKind.CoalesceExpression, SyntaxKind.Interpolation)
            || (binaryExpression.Parent is ConditionalExpressionSyntax parent && parent.Condition == binaryExpression);

        return ConditionalExpression(
            condition.ParenthesizeIf(!CSharpFacts.IsSingleTokenExpression(condition.Kind()), simplifiable: false),
            whenTrue.Parenthesize(),
            right.ParenthesizeIf(!right.IsKind(SyntaxKind.ThrowExpression)))
            .ParenthesizeIf(parenthesize, simplifiable: false)
            .WithTriviaFrom(binaryExpression)
            .WithFormatterAnnotation();
    }
}
