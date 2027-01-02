// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using CommandLine;

namespace Roslynator.CommandLine;

public abstract class AbstractFindSymbolCommandLineOptions : MSBuildCommandLineOptions
{
    [Value(
        index: 0,
        HelpText = "Path to one or more project/solution files.",
        MetaName = "<PROJECT|SOLUTION>")]
    public IEnumerable<string> Paths { get; set; }

    [Option(longName: "ignore-generated-code")]
    public bool IgnoreGeneratedCode { get; set; }

    [Option(
        longName: OptionNames.Match,
        HelpText = "C# expression that can be used as a expression body of a method 'bool M(ISymbol symbol)'.",
        MetaValue = "<EXPRESSION>")]
    public string Match { get; set; }

    [Option(
        longName: OptionNames.MatchFrom,
        HelpText = "Path to a C# code file that contains publicly accessible method with signature 'bool M(ISymbol symbol)'.",
        MetaValue = "<FILE_PATH>")]
    public string MatchFrom { get; set; }

    [Option(
        longName: OptionNames.SymbolKind,
        HelpText = "Space separated list of symbol kinds to be included. "
            + "Allowed values are class, delegate, enum, interface, struct, event, field, enum-field, const, method, property, indexer, member and type.")]
    public IEnumerable<string> SymbolKind { get; set; }

    [Option(
        longName: OptionNames.Unused,
        HelpText = "Search only for symbols that have zero references.")]
    public bool Unused { get; set; }

    [Option(
        longName: OptionNames.Visibility,
        HelpText = "Space separated list of visibilities of a type or a member. Allowed values are public, internal and private.",
        MetaValue = "<VISIBILITY>")]
    public IEnumerable<string> Visibility { get; set; }

    [Option(
        longName: OptionNames.WithAttribute,
        HelpText = "Space separated list of attributes that should be included.",
        MetaValue = "<METADATA_NAME>")]
    public IEnumerable<string> WithAttribute { get; set; }

    [Option(
        longName: OptionNames.WithoutAttribute,
        HelpText = "Space separated list of attributes that should be excluded.",
        MetaValue = "<METADATA_NAME>")]
    public IEnumerable<string> WithoutAttribute { get; set; }
}
