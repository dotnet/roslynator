// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System;
using Microsoft.CodeAnalysis;

namespace Roslynator;

internal readonly struct DiagnosticInfo
{
    public DiagnosticInfo(
        DiagnosticDescriptor descriptor,
        FileLinePositionSpan lineSpan,
        DiagnosticSeverity severity,
        string? message = null)
    {
        Descriptor = descriptor;
        LineSpan = lineSpan;
        Severity = severity;
        Message = message;
    }

    public DiagnosticDescriptor Descriptor { get; }

    public FileLinePositionSpan LineSpan { get; }

    public DiagnosticSeverity Severity { get; }

    // Message is stored as a text because Diagnostic would keep a syntax tree in memory
    public string? Message { get; }

    public static DiagnosticInfo Create(Diagnostic diagnostic, IFormatProvider? formatProvider = null)
    {
        return new(
            diagnostic.Descriptor,
            diagnostic.Location.GetMappedLineSpan(),
            diagnostic.Severity,
            diagnostic.GetMessage(formatProvider));
    }

    public string GetMessageOrTitle(IFormatProvider? formatProvider = null)
    {
        return (string.IsNullOrEmpty(Message))
            ? Descriptor.Title.ToString(formatProvider)
            : Message!;
    }
}
