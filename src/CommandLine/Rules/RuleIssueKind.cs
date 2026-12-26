// Copyright (c) .NET Foundation and Contributors. Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

namespace Roslynator.CommandLine.Rules;

internal enum RuleIssueKind
{
    RemovedRule,
    DuplicateKey,
    EntryOutsideSection,
    InvalidOptionValue,
    IneffectiveOption,
    MissingRequiredOption,
    ConflictingRules,
    PartiallyConfiguredRule,
    UndecidedRule,
}
