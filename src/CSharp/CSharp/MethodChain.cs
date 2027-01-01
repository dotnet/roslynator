// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Roslynator.CSharp;

internal readonly struct MethodChain : IEnumerable<SyntaxNode>
{
    public MethodChain(ExpressionSyntax expression)
    {
        Expression = expression;
    }

    public ExpressionSyntax Expression { get; }

    /// <summary>
    /// Gets a position on the line where the chain starts.
    /// If the chain starts with a string literal, which can span multiple lines, it is the end of the literal.
    /// </summary>
    public int GetStartLinePosition()
    {
        SyntaxNode? node = Expression.GetFirstToken().Parent;

        return (node is LiteralExpressionSyntax or InterpolatedStringExpressionSyntax)
            ? node.Span.End
            : Expression.SpanStart;
    }

    IEnumerator<SyntaxNode> IEnumerable<SyntaxNode>.GetEnumerator()
    {
        if (Expression is not null)
            return new EnumeratorImpl(this);

        return Empty.Enumerator<SyntaxNode>();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        if (Expression is not null)
            return new EnumeratorImpl(this);

        return Empty.Enumerator<SyntaxNode>();
    }

    public Enumerator GetEnumerator()
    {
        return new(this);
    }

    public struct Enumerator
    {
        private readonly MethodChain _chain;
        private SyntaxNode? _current;

        internal Enumerator(MethodChain chain)
        {
            _chain = chain;
            _current = null;
        }

        public bool MoveNext()
        {
            if (_current is null)
            {
                _current = _chain.Expression;

                return _current is not null;
            }

            ExpressionSyntax? last = GetLastChild(_current);

            if (last is not null)
            {
                _current = last;
            }
            else
            {
                while (_current != _chain.Expression
                    && IsFirstChild(_current))
                {
                    _current = _current.Parent!;
                }

                if (_current == _chain.Expression)
                {
                    _current = null;
                    return false;
                }

                _current = GetPreviousSibling(_current);
            }

            return true;
        }

        private static ExpressionSyntax? GetLastChild(SyntaxNode node)
        {
            switch (node?.Kind())
            {
                case SyntaxKind.ConditionalAccessExpression:
                    return ((ConditionalAccessExpressionSyntax)node).WhenNotNull;
                case SyntaxKind.MemberBindingExpression:
                    return ((MemberBindingExpressionSyntax)node).Name;
                case SyntaxKind.SimpleMemberAccessExpression:
                    return ((MemberAccessExpressionSyntax)node).Name;
                case SyntaxKind.ElementAccessExpression:
                    return ((ElementAccessExpressionSyntax)node).Expression;
                case SyntaxKind.InvocationExpression:
                    return ((InvocationExpressionSyntax)node).Expression;
            }

            return null;
        }

        private static ExpressionSyntax? GetPreviousSibling(SyntaxNode node)
        {
            SyntaxNode? parent = node.Parent;

            switch (parent?.Kind())
            {
                case SyntaxKind.ConditionalAccessExpression:
                {
                    var conditionalAccess = (ConditionalAccessExpressionSyntax)parent;

                    if (conditionalAccess.WhenNotNull == node)
                        return conditionalAccess.Expression;

                    break;
                }
                case SyntaxKind.SimpleMemberAccessExpression:
                {
                    var memberAccess = (MemberAccessExpressionSyntax)parent;

                    if (memberAccess.Name == node)
                        return memberAccess.Expression;

                    break;
                }
            }

            return null;
        }

        private static bool IsFirstChild(SyntaxNode node)
        {
            SyntaxNode parent = node.Parent!;

            switch (parent.Kind())
            {
                case SyntaxKind.ConditionalAccessExpression:
                    return ((ConditionalAccessExpressionSyntax)parent).Expression == node;
                case SyntaxKind.SimpleMemberAccessExpression:
                    return ((MemberAccessExpressionSyntax)parent).Expression == node;
            }

            return true;
        }

        public readonly SyntaxNode Current => _current ?? throw new InvalidOperationException();

        public void Reset()
        {
            _current = null;
        }

        public override readonly bool Equals(object obj) => throw new NotSupportedException();

        public override readonly int GetHashCode() => throw new NotSupportedException();
    }

    private class EnumeratorImpl : IEnumerator<SyntaxNode>
    {
        private Enumerator _en;

        internal EnumeratorImpl(in MethodChain methodChain)
        {
            _en = new Enumerator(methodChain);
        }

        public SyntaxNode Current => _en.Current;

        object IEnumerator.Current => _en.Current;

        public bool MoveNext() => _en.MoveNext();

        void IEnumerator.Reset() => _en.Reset();

        void IDisposable.Dispose()
        {
        }
    }
}
