// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Roslynator.CSharp.Analysis.UnusedMember;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnusedMemberAnalyzer : BaseDiagnosticAnalyzer
{
    private static ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get
        {
            if (_supportedDiagnostics.IsDefault)
            {
                Immutable.InterlockedInitialize(ref _supportedDiagnostics, DiagnosticRules.RemoveUnusedMemberDeclaration);
            }

            return _supportedDiagnostics;
        }
    }

    public override void Initialize(AnalysisContext context)
    {
        base.Initialize(context);

        context.RegisterSyntaxNodeAction(
            f => AnalyzeTypeDeclaration(f),
            SyntaxKind.ClassDeclaration,
#if ROSLYN_4_0
            SyntaxKind.RecordStructDeclaration,
#endif
            SyntaxKind.StructDeclaration);
    }

    [SuppressMessage("Simplification", "RCS1180:Inline lazy initialization.")]
    private static void AnalyzeTypeDeclaration(SyntaxNodeAnalysisContext context)
    {
        var typeDeclaration = (TypeDeclarationSyntax)context.Node;

        if (typeDeclaration.Modifiers.Contains(SyntaxKind.PartialKeyword))
            return;

        SemanticModel semanticModel = context.SemanticModel;
        CancellationToken cancellationToken = context.CancellationToken;

        INamedTypeSymbol declarationSymbol = null;
        ImmutableArray<AttributeData> attributes = default;
        var isInlineArray = false;

#if ROSLYN_4_0
        if (typeDeclaration.IsKind(SyntaxKind.StructDeclaration, SyntaxKind.RecordStructDeclaration))
#else
        if (typeDeclaration.IsKind(SyntaxKind.StructDeclaration))
#endif
        {
            declarationSymbol = semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken);

            attributes = declarationSymbol.GetAttributes();

            if (attributes.Any(f => f.AttributeClass.HasMetadataName(MetadataNames.System_Runtime_InteropServices_StructLayoutAttribute)))
                return;

            isInlineArray = typeDeclaration.IsKind(SyntaxKind.StructDeclaration)
                && attributes.Any(f => f.AttributeClass.HasMetadataName(MetadataNames.System_Runtime_CompilerServices_InlineArrayAttribute));
        }

        bool? canContainUnityScriptMethods = null;

        var walker = new UnusedMemberWalker(semanticModel, cancellationToken);

        foreach (MemberDeclarationSyntax member in GetMembers(typeDeclaration))
        {
            if (member.ContainsDiagnostics)
                continue;

            if (member.ContainsUnbalancedIfElseDirectives(member.Span))
                continue;

            switch (member)
            {
                case DelegateDeclarationSyntax declaration:
                {
                    if (SyntaxAccessibility<DelegateDeclarationSyntax>.Instance.GetAccessibility(declaration) == Accessibility.Private)
                        walker.AddDelegate(declaration.Identifier.ValueText, declaration);

                    break;
                }
                case EventDeclarationSyntax declaration:
                {
                    if (declaration.ExplicitInterfaceSpecifier is null
                        && SyntaxAccessibility<EventDeclarationSyntax>.Instance.GetAccessibility(declaration) == Accessibility.Private)
                    {
                        walker.AddNode(declaration.Identifier.ValueText, declaration);
                    }

                    break;
                }
                case EventFieldDeclarationSyntax declaration:
                {
                    if (SyntaxAccessibility<EventFieldDeclarationSyntax>.Instance.GetAccessibility(declaration) == Accessibility.Private)
                        walker.AddNodes(declaration.Declaration);

                    break;
                }
                case FieldDeclarationSyntax declaration:
                {
                    SyntaxTokenList modifiers = declaration.Modifiers;

                    if (isInlineArray
                        && !modifiers.Contains(SyntaxKind.StaticKeyword)
                        && !modifiers.Contains(SyntaxKind.ConstKeyword))
                    {
                        break;
                    }

                    if (SyntaxAccessibility<FieldDeclarationSyntax>.Instance.GetAccessibility(declaration) == Accessibility.Private)
                        walker.AddNodes(declaration.Declaration, isConst: modifiers.Contains(SyntaxKind.ConstKeyword));

                    break;
                }
                case MethodDeclarationSyntax declaration:
                {
                    SyntaxTokenList modifiers = declaration.Modifiers;

                    if (declaration.ExplicitInterfaceSpecifier is not null
                        || declaration.AttributeLists.Any()
                        || SyntaxAccessibility<MethodDeclarationSyntax>.Instance.GetAccessibility(declaration) != Accessibility.Private)
                    {
                        break;
                    }

                    string methodName = declaration.Identifier.ValueText;

                    if (IsMainMethod(declaration, modifiers, methodName))
                        break;

                    if ((declaration.ReturnsVoid()
                        || (methodName == "Start"
                            && semanticModel.GetDeclaredSymbol(declaration, cancellationToken)?.ReturnType.SpecialType == SpecialType.System_Collections_IEnumerator))
                        && context.IsUnityCodeAnalysisEnabled() == true)
                    {
                        if (canContainUnityScriptMethods is null)
                        {
                            if (declarationSymbol is null)
                                declarationSymbol = semanticModel.GetDeclaredSymbol(typeDeclaration, context.CancellationToken);

                            canContainUnityScriptMethods = declarationSymbol.InheritsFrom(UnityScriptMethods.MonoBehaviourClassName);
                        }

                        if (canContainUnityScriptMethods == true
                            && UnityScriptMethods.MethodNames.Contains(methodName))
                        {
                            break;
                        }
                    }

                    walker.AddNode(methodName, declaration);

                    break;
                }
                case PropertyDeclarationSyntax declaration:
                {
                    if (declaration.ExplicitInterfaceSpecifier is null
                        && SyntaxAccessibility<PropertyDeclarationSyntax>.Instance.GetAccessibility(declaration) == Accessibility.Private)
                    {
                        walker.AddNode(declaration.Identifier.ValueText, declaration);
                    }

                    break;
                }
            }
        }

        Collection<NodeSymbolInfo> nodes = walker.Nodes;

        if (nodes.Count == 0)
            return;

        if (ShouldAnalyzeDebuggerDisplayAttribute()
            && nodes.Any(f => f.CanBeInDebuggerDisplayAttribute))
        {
            if (attributes.IsDefault)
                attributes = semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken).GetAttributes();

            string value = attributes
                .FirstOrDefault(f => f.AttributeClass.HasMetadataName(MetadataNames.System_Diagnostics_DebuggerDisplayAttribute))?
                .ConstructorArguments
                .SingleOrDefault(shouldThrow: false)
                .Value?
                .ToString();

            if (value is not null)
                RemoveMethodsAndPropertiesThatAreInDebuggerDisplayAttributeValue(value, ref nodes);
        }

        if (nodes.Count > 0)
        {
            walker.Visit(typeDeclaration);

            foreach (NodeSymbolInfo node in nodes)
                ReportDiagnostic(context, node.Node);
        }

        bool ShouldAnalyzeDebuggerDisplayAttribute()
        {
            foreach (AttributeListSyntax attributeList in typeDeclaration.AttributeLists)
            {
                foreach (AttributeSyntax attribute in attributeList.Attributes)
                {
                    if (attribute.ArgumentList?.Arguments.Count(f => f.NameEquals is null) == 1)
                        return true;
                }
            }

            return false;
        }
    }

    private static IEnumerable<MemberDeclarationSyntax> GetMembers(TypeDeclarationSyntax typeDeclaration)
    {
        foreach (MemberDeclarationSyntax member in typeDeclaration.Members)
        {
#if ROSLYN_5_0
            if (member is ExtensionBlockDeclarationSyntax extensionBlock)
            {
                foreach (MemberDeclarationSyntax extensionMember in extensionBlock.Members)
                    yield return extensionMember;

                continue;
            }
#endif
            yield return member;
        }
    }

    private static bool IsMainMethod(MethodDeclarationSyntax methodDeclaration, SyntaxTokenList modifiers, string methodName)
    {
        return string.Equals(methodName, "Main", StringComparison.Ordinal)
            && modifiers.Contains(SyntaxKind.StaticKeyword)
            && methodDeclaration.TypeParameterList is null
            && methodDeclaration.ParameterList?.Parameters.Count <= 1;
    }

    private static void RemoveMethodsAndPropertiesThatAreInDebuggerDisplayAttributeValue(
        string value,
        ref Collection<NodeSymbolInfo> nodes)
    {
        int length = value.Length;

        if (length == 0)
            return;

        for (int i = 0; i < length; i++)
        {
            switch (value[i])
            {
                case '{':
                {
                    i++;

                    int startIndex = i;

                    while (i < length)
                    {
                        char ch = value[i];

                        if (ch == '}'
                            || ch == ','
                            || ch == '(')
                        {
                            int nameLength = i - startIndex;

                            if (nameLength > 0)
                            {
                                for (int j = nodes.Count - 1; j >= 0; j--)
                                {
                                    NodeSymbolInfo nodeSymbolInfo = nodes[j];

                                    if (nodeSymbolInfo.CanBeInDebuggerDisplayAttribute
                                        && string.CompareOrdinal(nodeSymbolInfo.Name, 0, value, startIndex, nameLength) == 0)
                                    {
                                        nodes.RemoveAt(j);

                                        if (nodes.Count == 0)
                                            return;
                                    }
                                }
                            }

                            if (ch != '}')
                            {
                                i++;

                                while (i < length
                                    && value[i] != '}')
                                {
                                    i++;
                                }
                            }

                            break;
                        }

                        i++;
                    }

                    break;
                }
                case '}':
                {
                    return;
                }
                case '\\':
                {
                    i++;
                    break;
                }
            }
        }
    }

    private static void ReportDiagnostic(SyntaxNodeAnalysisContext context, SyntaxNode node)
    {
        if (node is VariableDeclaratorSyntax variableDeclarator)
        {
            var variableDeclaration = (VariableDeclarationSyntax)variableDeclarator.Parent;

            if (variableDeclaration.Variables.Count == 1)
            {
                ReportDiagnostic(context, variableDeclaration.Parent, CSharpFacts.GetTitle(variableDeclaration.Parent));
            }
            else
            {
                ReportDiagnostic(context, variableDeclarator, CSharpFacts.GetTitle(variableDeclaration.Parent));
            }
        }
        else
        {
            ReportDiagnostic(context, node, CSharpFacts.GetTitle(node));
        }
    }

    private static void ReportDiagnostic(SyntaxNodeAnalysisContext context, SyntaxNode node, string declarationName)
    {
        DiagnosticHelpers.ReportDiagnostic(context, DiagnosticRules.RemoveUnusedMemberDeclaration, CSharpUtility.GetIdentifier(node), declarationName);
    }
}
