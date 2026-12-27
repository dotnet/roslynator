// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Roslynator.CSharp;
using Roslynator.CSharp.Syntax;

namespace Roslynator.CodeAnalysis.CSharp;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UseIsKindInsteadOfKindComparisonAnalyzer : BaseDiagnosticAnalyzer
{
    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, CodeAnalysisDiagnosticRules.UseIsKindInsteadOfKindComparison);

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterSyntaxNodeAction(f => AnalyzeBinaryExpression(f), SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression);
    }

    private static void AnalyzeBinaryExpression(SyntaxNodeAnalysisContext context)
    {
        var binaryExpression = (BinaryExpressionSyntax)context.Node;

        if (binaryExpression.ContainsDiagnostics)
            return;

        IsKindExpressionInfo info = IsKindExpressionInfo.Create(
            binaryExpression,
            context.SemanticModel,
            syntaxNodeExtensionOnly: false,
            cancellationToken: context.CancellationToken);

        if (info.Style is not (IsKindExpressionStyle.Kind
            or IsKindExpressionStyle.KindConditional
            or IsKindExpressionStyle.NotKind
            or IsKindExpressionStyle.NotKindConditional))
        {
            return;
        }

        Optional<object> constantValue = context.SemanticModel.GetConstantValue(info.KindExpression, context.CancellationToken);

        if (!constantValue.HasValue)
            return;

        if (constantValue.Value is not ushort)
            return;

        if (binaryExpression.WalkUpParentheses().SpanContainsDirectives())
            return;

        if (!CanCallIsKind(info.Expression, context.SemanticModel, context.CancellationToken))
            return;

        DiagnosticHelpers.ReportDiagnostic(
            context,
            CodeAnalysisDiagnosticRules.UseIsKindInsteadOfKindComparison,
            binaryExpression);
    }

    // 'IsKind' cannot be called on a nullable struct (e.g. 'SyntaxToken?') or when namespace 'Microsoft.CodeAnalysis' is not imported
    private static bool CanCallIsKind(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        ITypeSymbol typeSymbol = semanticModel.GetTypeSymbol(expression, cancellationToken);

        if (typeSymbol is null)
            return false;

        foreach (ISymbol symbol in semanticModel.LookupSymbols(expression.SpanStart, typeSymbol, "IsKind", includeReducedExtensionMethods: true))
        {
            if (symbol.ContainingType.HasMetadataName(RoslynMetadataNames.Microsoft_CodeAnalysis_CSharpExtensions))
                return true;
        }

        return false;
    }
}
