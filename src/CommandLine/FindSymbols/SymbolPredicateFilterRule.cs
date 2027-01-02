// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using Microsoft.CodeAnalysis;

namespace Roslynator.FindSymbols;

internal class SymbolPredicateFilterRule : SymbolFilterRule
{
    public SymbolPredicateFilterRule(Func<ISymbol, bool> predicate)
    {
        Predicate = predicate;
    }

    public override SymbolFilterReason Reason => SymbolFilterReason.Other;

    public Func<ISymbol, bool> Predicate { get; }

    public override bool IsApplicable(ISymbol value)
    {
        return !value.IsKind(SymbolKind.Namespace);
    }

    public override bool IsMatch(ISymbol value)
    {
        return Predicate(value);
    }
}
