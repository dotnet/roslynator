using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Roslynator.CSharp.Analysis;
using Roslynator.CSharp.Syntax;

namespace Roslynator.CSharp.CSharp.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SimplifyNumericComparisonAnalyzer : BaseDiagnosticAnalyzer
{
    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
            {
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.SimplifyNumericComparison);
            }

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterSyntaxNodeAction(
            f => AnalyzeComparison(f),
            SyntaxKind.EqualsExpression,
            SyntaxKind.GreaterThanExpression,
            SyntaxKind.GreaterThanOrEqualExpression,
            SyntaxKind.LessThanExpression,
            SyntaxKind.LessThanOrEqualExpression);
    }

    private static void AnalyzeComparison(SyntaxNodeAnalysisContext context)
    {
        var binaryExpression = (BinaryExpressionSyntax)context.Node;

        BinaryExpressionInfo info = SyntaxInfo.BinaryExpressionInfo(binaryExpression);

        if (!info.Success)
            return;

        ExpressionSyntax subtraction;

        if (info.Left.IsNumericLiteralExpression("0"))
        {
            subtraction = info.Right;
        }
        else if (info.Right.IsNumericLiteralExpression("0"))
        {
            subtraction = info.Left;
        }
        else
        {
            return;
        }

        if (subtraction.IsKind(SyntaxKind.SubtractExpression)
            && CanBeSimplified(subtraction, isEquality: binaryExpression.IsKind(SyntaxKind.EqualsExpression), context.SemanticModel, context.CancellationToken))
        {
            DiagnosticHelpers.ReportDiagnostic(
                context,
                DiagnosticRules.SimplifyNumericComparison,
                binaryExpression);
        }
    }

    private static bool CanBeSimplified(
        ExpressionSyntax subtraction,
        bool isEquality,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        // type with user-defined operator '-' does not have to define comparison operators
        if (semanticModel.GetSymbol(subtraction, cancellationToken) is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator })
            return false;

        var subtractExpression = (BinaryExpressionSyntax)subtraction;

        // comparison of operands may not use the same conversion as the subtraction
        if (semanticModel.GetConversion(subtractExpression.Left, cancellationToken).IsUserDefined
            || semanticModel.GetConversion(subtractExpression.Right, cancellationToken).IsUserDefined)
        {
            return false;
        }

        ITypeSymbol typeSymbol = semanticModel.GetTypeSymbol(subtraction, cancellationToken);

        if (typeSymbol?.IsNullableType() == true)
        {
            // 'a - b == 0' is false but 'a == b' is true if both operands are null
            if (isEquality)
                return false;

            typeSymbol = ((INamedTypeSymbol)typeSymbol).TypeArguments[0];
        }

        switch (typeSymbol?.SpecialType)
        {
            case SpecialType.System_Int32:
            case SpecialType.System_Int64:
            case SpecialType.System_IntPtr:
            case SpecialType.System_Decimal:
                return true;
            // 'a - b > 0' is true for unsigned integers even if 'a' is less than 'b'
            case SpecialType.System_UInt32:
            case SpecialType.System_UInt64:
            case SpecialType.System_UIntPtr:
                return isEquality;
            // 'a - b' is NaN if both operands are infinity
            default:
                return false;
        }
    }
}
