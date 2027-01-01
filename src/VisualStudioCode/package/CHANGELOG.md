# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [5.2.0] - 2027-01-01

### Added

- [CLI] Add command `rules audit` to find problems in the configuration of Roslynator analyzers ([PR](https://github.com/dotnet/roslynator/pull/1907))
  - It finds rules that are disabled by default and have no configured severity, missing required options, invalid severities and option values, options of disabled rules, configured rules with no matching analyzer, duplicate keys and conflicting rules.
  - Use option `--fix` to fix issues. Missing required options and conflicting rules are fixed according to existing code.
  - Use option `--fail-on-issues` to return a non-zero exit code, for example in CI. Rules that are not configured are not considered as issues.
- [CLI] Add command `rules configure` to enable Roslynator analyzers that are disabled by default according to existing code ([PR](https://github.com/dotnet/roslynator/pull/1986))
  - It adds rules that existing code already complies with to `.editorconfig`, together with values of their options. Rules that are already configured are not changed.
  - Use option `--config-file` to specify which `.editorconfig` should be changed if there are more of them.
  - Use option `--mode all` to enable all rules that can be enabled.
  - Use option `--severity` to change severity of enabled rules. Default is `suggestion`.
  - Use option `--dry-run` to show the result without changing any file.
- [CLI] Add command `symbol remove` to remove declarations of symbols, for example `symbol remove --unused` ([PR](https://github.com/dotnet/roslynator/pull/1988))
  - At least one of options `--unused`, `--symbol-kind`, `--visibility`, `--with-attribute` and `--without-attribute` is required.
  - Use option `--dry-run` to list symbols without changing files.
  - It replaces option `--remove` of command `symbol find`. The option is still supported but it is no longer listed in help.
- Add analyzer "Compared type does not implement IComparable" ([RCS1269](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1269)) ([PR](https://github.com/dotnet/roslynator/pull/1957) by @farisbasha)
- Add analyzer "Call 'IsKind' instead of comparing 'Kind'" ([RCS9012](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS9012)) ([PR](https://github.com/dotnet/roslynator/pull/1820))
- [CLI] Add members of extension blocks (C# 14) to the output of commands `list-symbols` and `generate-doc` ([PR](https://github.com/dotnet/roslynator/pull/1961))
- [CLI] Display a warning when a project is not loaded properly, for example when it does not exist or its SDK is not found ([PR](https://github.com/dotnet/roslynator/pull/1959))
- [CLI] Display a warning when NuGet packages of a project are not restored ([PR](https://github.com/dotnet/roslynator/pull/1959))

### Breaking

- [CLI] Command `generate-doc` no longer deletes the output directory ([PR](https://github.com/dotnet/roslynator/pull/1943))
  - The command fails if the output directory is not empty.
  - Delete the content of the directory before running the command or use option `--no-delete` to keep existing files.

### Changed

- [CLI] Rename commands `find-symbol`, `list-symbols` and `rename-symbol` to `symbol find`, `symbol list` and `symbol rename` ([PR](https://github.com/dotnet/roslynator/pull/1984))
  - The original names are still supported.
- [CLI] Command `analyze` with option `--output` writes an empty report when no diagnostics are found, in all formats (`xml`, `gitlab`, `sarif`) ([PR](https://github.com/dotnet/roslynator/pull/1948))
  - Previously, no file was written and an existing file kept the diagnostics from an earlier run.
  - The file is still not written when a project or solution fails to load and no diagnostics are found.
- Analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) no longer suggests replacing `list.Select(...).ToList()` with `list.ConvertAll(...)` ([PR](https://github.com/dotnet/roslynator/pull/1925))
  - The replacement brings no benefit on modern .NET.
  - Other suggestions of [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) are not affected.
- [CLI] Clarify versions in the help header and in the diagnostic output ([PR](https://github.com/dotnet/roslynator/pull/1908))
  - The help header says that the tool uses the given version of Roslyn.
  - The diagnostic output labels the version of the tool as "Roslynator Command Line Tool Version" instead of "Roslynator Version".
- [CLI] Hide option `--culture` of command `format` from help ([PR](https://github.com/dotnet/roslynator/pull/1987))
  - The option has no effect. It is still accepted.

### Removed

- [CLI] Remove obsolete command `migrate` ([PR](https://github.com/dotnet/roslynator/pull/1987))
  - The command only migrated configuration to version 3.0 of the analyzers.
- [CLI] Remove obsolete option `--end-of-line` (command `format`) ([PR](https://github.com/dotnet/roslynator/pull/1987))
  - The option had no effect.

### Fixed

- Fix refactoring [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189) to not introduce conflicting local variable names ([PR](https://github.com/dotnet/roslynator/pull/1895) by @Cohenjikan)
- Fix code fix for [RCS1260](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1260) to add trailing comma to the correct place when the last element ends with a nested initializer, collection expression, `switch` expression or property pattern ([PR](https://github.com/dotnet/roslynator/pull/1904))
- Fix analyzer ROS0003 to report every enabled analyzer whose required option is not set ([PR](https://github.com/dotnet/roslynator/pull/1906))
  - Previously, some analyzers were not reported when more required options were missing at once.
  - [RCS0020](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0020), [RCS0021](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0021), [RCS0058](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0058), [RCS0059](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0059), [RCS0060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0060), [RCS0061](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0061), [RCS1260](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1260) and [RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264) were never reported.
- Fix analyzer [RCS1102](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1102) to not report a class that contains only nested types if any of them is a non-static class or a struct ([PR](https://github.com/dotnet/roslynator/pull/1909))
- Fix analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) to not report a long line of text with an interpolation inside a multi-line raw or verbatim interpolated string ([PR](https://github.com/dotnet/roslynator/pull/1910))
- Fix analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) to not report a long single-line raw string literal that is already on its own line ([PR](https://github.com/dotnet/roslynator/pull/1910))
- Fix analyzer [RCS1155](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1155) to not report string comparison in an expression tree, e.g. in a LINQ query over `IQueryable<T>` ([PR](https://github.com/dotnet/roslynator/pull/1911))
- Fix analyzer [RCS1256](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1256) to not report null checks in methods that override a base method or implement an interface member ([PR](https://github.com/dotnet/roslynator/pull/1912))
- Fix analyzer [RCS1139](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1139) to not report a partial declaration when its summary is provided by another part ([PR](https://github.com/dotnet/roslynator/pull/1913))
- Fix refactoring [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189) to not throw in a `switch` section and to not remove comments next to braces when inverting recursively ([PR](https://github.com/dotnet/roslynator/pull/1915))
- Fix code fix for [RCS0058](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0058) to not remove comments and directives at the end of the file (when `roslynator_new_line_at_end_of_file = false`) ([PR](https://github.com/dotnet/roslynator/pull/1918))
- Fix analyzer [RCS1207](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1207) to not suggest converting method group to anonymous function when subscribing to or unsubscribing from an event ([PR](https://github.com/dotnet/roslynator/pull/1919))
  - An event handler converted to an anonymous function could not be unsubscribed.
- Fix code fix for [RCS1210](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1210) to not generate `Task?.CompletedTask` when nullable reference types are enabled ([PR](https://github.com/dotnet/roslynator/pull/1920))
- Fix code fix for [RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264) to not fail when `var (a, b)` deconstructs a type other than a tuple, e.g. `foreach (var (key, value) in dictionary)` ([PR](https://github.com/dotnet/roslynator/pull/1921))
- Fix inversion of floating point comparison, e.g. `x > 1` is inverted to `!(x > 1)` instead of `x <= 1` because the result is different when `x` is `NaN` ([PR](https://github.com/dotnet/roslynator/pull/1922))
  - This applies to code fixes for [RCS1049](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1049), [RCS1073](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1073), [RCS1104](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1104), [RCS1208](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1208), [RCS1218](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1218) and [RCS1236](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1236) and to refactorings that invert a condition, e.g. [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189).
- Fix analyzer [RCS1268](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1268) to not report comparison when the result could change ([PR](https://github.com/dotnet/roslynator/pull/1923))
  - Unsigned integers are reported only for `==`, nullable types are not reported for `==`.
  - Floating point types and types with user-defined operator `-` or user-defined conversion to a number are not reported.
- Fix "Fix All" for [RCS1032](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1032) to not produce invalid code when redundant parentheses are nested, e.g. `!(a.Equals((!b)))` ([PR](https://github.com/dotnet/roslynator/pull/1924))
- Fix analyzers [RCS1014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014) and [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) to not suggest replacing a collection expression with explicit creation when `roslynator_use_collection_expression = true`, unless the creation type style is `explicit` ([PR](https://github.com/dotnet/roslynator/pull/1926))
- Fix analyzer [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) to not report collection expression that cannot be converted to object creation (e.g. target type is an interface or the expression contains a spread element) ([PR](https://github.com/dotnet/roslynator/pull/1927))
- Fix refactoring [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189) to not produce invalid code when the last statement is followed by a comment ([PR](https://github.com/dotnet/roslynator/pull/1929))
- Fix refactoring [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189) (when `if` is followed only by a jump statement) and analyzer [RCS1061](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1061) to not introduce a local variable that conflicts with a variable in another `switch` section ([PR](https://github.com/dotnet/roslynator/pull/1930))
- Fix analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) to not suggest swapping `OrderBy`/`OrderByDescending` with `Where` whose predicate uses the element's index, e.g. `items.OrderBy(x => x).Where((x, i) => i > 0)` ([PR](https://github.com/dotnet/roslynator/pull/1931))
- Fix analyzer [RCS1190](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1190) to not join raw string literals ([PR](https://github.com/dotnet/roslynator/pull/1932))
  - The code fix produced code that does not compile.
- Fix analyzer [RCS1231](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1231) to not report a parameter that is assigned only in some code paths (e.g. inside `if` or a loop) or passed by `ref` ([PR](https://github.com/dotnet/roslynator/pull/1933))
- Fix analyzer [RCS1174](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1174) and refactoring [RR0209](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0209) to not remove `async` from a method that contains `await foreach` or `await using` ([PR](https://github.com/dotnet/roslynator/pull/1935))
- Fix analyzers [RCS1013](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1013), [RCS1020](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1020), [RCS1139](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1139), [RCS1141](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1141), [RCS1142](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1142), [RCS1226](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1226), [RCS1228](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1228), [RCS1232](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1232), [RCS1243](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1243), [RCS1253](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1253) and [RCS1263](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1263) to not report the same diagnostic twice in a documentation comment of a type with a primary constructor ([PR](https://github.com/dotnet/roslynator/pull/1936))
  - This also fixes 'Fix All' for [RCS1228](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1228) and [RCS1263](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1263), which failed in that case
- Fix code fix for [RCS1084](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1084) to not generate invalid cast such as `(int??)` and to not change the value when the other branch is `default` ([PR](https://github.com/dotnet/roslynator/pull/1937))
- [CLI] Fix command `format` to save changes when it is run on a solution ([PR](https://github.com/dotnet/roslynator/pull/1938))
  - A file that is included in more than one project (or target framework) is formatted and counted once
- Fix analyzer [RCS1056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1056) to not throw when an alias refers to a tuple, array or pointer (C# 12) ([PR](https://github.com/dotnet/roslynator/pull/1939))
- Fix code fix for [RCS1124](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1124) to not throw when the type of the variable contains an anonymous type ([PR](https://github.com/dotnet/roslynator/pull/1940))
- Fix analyzer [RCS1211](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1211) to not report `else` in top-level statements where the code fix throws an exception ([PR](https://github.com/dotnet/roslynator/pull/1941))
- Fix code fix for [RCS1257](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1257) to not throw for zero value, e.g. `(RegexOptions)0`, and to not change the value of the expression (wrong field, missing parentheses) ([PR](https://github.com/dotnet/roslynator/pull/1942))
- [CLI] Fix command `generate-doc` to not delete the generated root file ([PR](https://github.com/dotnet/roslynator/pull/1943))
- [CLI] Fix command `generate-doc` to not generate documentation of types excluded with `--include` or `--exclude` ([PR](https://github.com/dotnet/roslynator/pull/1943))
- [CLI] Fix command `generate-doc` to not list excluded types, namespaces that contain only excluded types and members from excluded files ([PR](https://github.com/dotnet/roslynator/pull/1943))
- Fix analyzer [RCS1112](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1112) to not combine `Where` calls whose predicate uses an index ([PR](https://github.com/dotnet/roslynator/pull/1944))
- Fix analyzer [RCS1174](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1174) and refactoring [RR0209](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0209) to not remove `async` from a method that contains `using` declaration in a nested block ([PR](https://github.com/dotnet/roslynator/pull/1945))
- [CLI] Fix `analyze` command to write `gitlab` and `sarif` reports without a byte order mark ([PR](https://github.com/dotnet/roslynator/pull/1946))
- [CLI] Fix `--include` and `--exclude` in command `rename-symbol` to be relative to the directory of the project or solution ([PR](https://github.com/dotnet/roslynator/pull/1947))
- [CLI] Fix command `fix` to not format or add file banner to files excluded with `--include` or `--exclude` ([PR](https://github.com/dotnet/roslynator/pull/1947))
- [CLI] Fix GitLab report of command `analyze` to contain relative paths even if no file filter is used ([PR](https://github.com/dotnet/roslynator/pull/1949))
  - If multiple projects or solutions are analyzed, paths are relative to their common directory.
  - Fingerprints of existing issues may change once because they contain the path.
- [CLI] Fix commands `find-symbol`, `list-symbols` and `generate-doc` to not fail when the code contains an extension block (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1950))
- [CLI] Fix help text of `--ignore-compiler-diagnostics` (command `analyze`) and `--file-banner` (command `fix`) ([PR](https://github.com/dotnet/roslynator/pull/1951))
- [CLI] Fix supported .NET SDK versions in the NuGet readme ([PR](https://github.com/dotnet/roslynator/pull/1951))
- [CLI] Fix examples in the documentation of command `rename-symbol` ([PR](https://github.com/dotnet/roslynator/pull/1951))
  - Use `--new-name-from` and `--match-from` when the value is a path to a file.
  - Fix quoting in the example with lambda parameters so it works in bash and zsh.
- [CLI] Fix command `spellcheck` to not read escape sequence in string literal as part of a word ([PR](https://github.com/dotnet/roslynator/pull/1952))
- [CLI] Display only a message instead of a stack trace when an error is caused by invalid input, such as a path that does not exist ([PR](https://github.com/dotnet/roslynator/pull/1953))
  - The stack trace is still displayed with `--verbosity diagnostic`.
- [CLI] Create missing directory for a file specified with option `--output` (commands `analyze` and `list-symbols`) ([PR](https://github.com/dotnet/roslynator/pull/1953))
- [CLI] Fix command `find-symbol` to not ignore option `--remove` when the path is a project ([PR](https://github.com/dotnet/roslynator/pull/1954))
- [CLI] Fix `--include` and `--exclude` to not exclude every file outside the directory of the project or solution; such a file can be matched with a pattern that starts with `**` or `../` ([PR](https://github.com/dotnet/roslynator/pull/1956))
- [CLI] Fix commands `analyze`, `format`, `generate-doc`, `list-symbols`, `lloc`, `loc` and `rename-symbol` to skip projects in an unsupported language (F#) instead of failing with an exception ([PR](https://github.com/dotnet/roslynator/pull/1960))
- Fix `SymbolRenamer.RenameSymbolsAsync` to skip projects in an unsupported language (F#) when renaming symbols in a solution or a list of projects ([PR](https://github.com/dotnet/roslynator/pull/1960))
- [CLI] Fix command `list-symbols` with option `--external-assemblies` to not list methods that the compiler generates for members of extension blocks ([PR](https://github.com/dotnet/roslynator/pull/1961))
- [CLI] Fix command `list-symbols` to not fail when a method returns a tuple and its parameter has an attribute ([PR](https://github.com/dotnet/roslynator/pull/1961))
- [CLI] Fix command `list-symbols` with option `--wrap-list parameters` to not wrap a tuple in the return type ([PR](https://github.com/dotnet/roslynator/pull/1961))
- [CLI] Fix command `generate-doc` with `--files-layout flat-namespaces` to not fail if a type declares an operator ([PR](https://github.com/dotnet/roslynator/pull/1962))
- [CLI] Fix command `generate-doc` with `--files-layout flat-namespaces` to not overwrite files of generic types and explicit interface implementations ([PR](https://github.com/dotnet/roslynator/pull/1962))
- [CLI] Fix command `generate-doc` to use valid and unique names of directories for explicitly implemented operators and generic methods ([PR](https://github.com/dotnet/roslynator/pull/1962))
- [CLI] Fix command `generate-doc` to generate a page for the global namespace, so links to it are no longer broken ([PR](https://github.com/dotnet/roslynator/pull/1964))
- [CLI] Fix command `find-symbol --remove` ([PR](https://github.com/dotnet/roslynator/pull/1965))
  - It no longer fails or removes unrelated code when both a type and its members are found
  - It no longer removes a type when only its primary constructor is found
  - It no longer removes a top-level statement
- [CLI] Fix command `find-symbol --unused` to not report class `Program` with top-level statements ([PR](https://github.com/dotnet/roslynator/pull/1965))
- [CLI] Fix GitLab and SARIF reports of command `analyze` to contain the message of a diagnostic instead of the title of a rule ([PR](https://github.com/dotnet/roslynator/pull/1967))
  - Compiler errors had an empty text because they do not have a title.
- [CLI] Fix command `generate-doc` to not fail if a Visual Basic project contains a module ([PR](https://github.com/dotnet/roslynator/pull/1968))
- [CLI] Fix command `generate-doc` with `--host sphinx` to generate working links to overloads ([PR](https://github.com/dotnet/roslynator/pull/1969))
- Fix analyzer [RCS1202](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1202) to not report access to a member declared in an extension block (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1970))
- Fix analyzer [RCS1231](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1231) to not report a parameter that is used as a `ref` receiver of an extension block member (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1971))
- Fix analyzer [RCS1118](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1118) to not report a local variable when a member of an extension block (C# 14) takes it by `ref` or when an extension property is assigned through it ([PR](https://github.com/dotnet/roslynator/pull/1972))
- Fix analyzers [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) and [RCS1170](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1170) to not report a field or property that is assigned using null-conditional assignment (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1973))
- Fix analyzer [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) to not report a field that is used as a receiver of an extension member with `ref` receiver, including members of extension blocks (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1973))
- Fix analyzer [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) to not report a field of a value type when a property of an extension block is assigned on it (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1973))
- Fix analyzer [RCS1132](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1132) to not report `GetHashCode` when the type also overrides `Equals(object)`, because removing it would cause CS0659 ([PR](https://github.com/dotnet/roslynator/pull/1977))
- Fix analyzers [RCS0009](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0009), [RCS0010](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0010), [RCS0012](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0012), [RCS0013](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0013), [RCS0023](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0023), [RCS0034](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0034), [RCS0036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0036), [RCS0063](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0063) and [RCS1055](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1055) to analyze extension blocks (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1978))
- [CLI] Fix command `analyze` to not report compiler diagnostics suppressed by a `DiagnosticSuppressor` ([PR](https://github.com/dotnet/roslynator/pull/1980))
- [CLI] Fix command `fix` to not fix diagnostics suppressed by a `DiagnosticSuppressor` ([PR](https://github.com/dotnet/roslynator/pull/1981))
- [CLI] Fix commands `analyze` and `fix` to not ignore a `DiagnosticSuppressor` when option `--supported-diagnostics` or `--ignored-diagnostics` is used ([PR](https://github.com/dotnet/roslynator/pull/1981))
- Fix analyzers [RCS1163](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1163), [RCS1164](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1164) and [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) to analyze members of extension blocks (C# 14) ([PR](https://github.com/dotnet/roslynator/pull/1982))
- Fix analyzer [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) to not suggest replacing `new ImmutableArray<T>()` with `[]`, which changes an uninitialized array to an empty one ([PR](https://github.com/dotnet/roslynator/pull/1985))
  - The same applies to any other struct with `CollectionBuilderAttribute`.
- [CLI] Fix command `generate-doc` to not ignore option `--include-system-namespace` ([PR](https://github.com/dotnet/roslynator/pull/1987))
- Fix refactoring [RR0034](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0034) to preserve the order of operations when expanding a compound assignment ([PR](https://github.com/dotnet/roslynator/pull/1990) by @ZainnQureshii)
- Fix analyzer [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146) to not report null comparisons that call an overloaded operator (except the generated operators of a record class) or a user-defined conversion, or that have a `dynamic` operand ([PR](https://github.com/dotnet/roslynator/pull/1992) by @ZainnQureshii)
- Fix analyzers [RCS1084](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1084), [RCS1128](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1128), [RCS1180](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1180) and [RCS1206](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1206) to not report null comparisons that call an overloaded operator (except the generated operators of a record class) or a user-defined conversion, or that have a `dynamic` operand ([PR](https://github.com/dotnet/roslynator/pull/1998))
- Fix analyzer [RCS0054](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0054) to not report a call chain on the same line as the end of a multi-line string literal ([PR](https://github.com/dotnet/roslynator/pull/1999))
- Fix analyzer [RCS1171](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1171) crash (AD0001) when the field is `dynamic` or a pointer ([PR](https://github.com/dotnet/roslynator/pull/2000))
- Fix analyzers [RCS1073](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1073), [RCS1103](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1103) and [RCS1173](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1173) and refactoring [RR0165](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0165) to not replace null comparisons that call an overloaded operator (except the generated operators of a record class) or a user-defined conversion, or that have a `dynamic` operand ([PR](https://github.com/dotnet/roslynator/pull/2001))
- Fix analyzer [RCS1249](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1249) to also report null-forgiving operator on an expression that is known to be not null, e.g. `typeof(C).Assembly!` ([PR](https://github.com/dotnet/roslynator/pull/1993) by @MattFromRVA)
- Fix analyzer [RCS1249](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1249) to not report an argument that may be null if the return value is annotated with `[return: NotNullIfNotNull]`, e.g. `Path.GetFileName(path!).Length` ([PR](https://github.com/dotnet/roslynator/pull/1993) by @MattFromRVA)

## [5.1.1] - 2026-12-26

### Added

- [CLI] Add support for .NET 11 ([PR](https://github.com/dotnet/roslynator/pull/1884) by @LiorBanai)

### Changed

- [CLI] Bump Roslyn to 5.13.0 ([PR](https://github.com/dotnet/roslynator/pull/1892))
- [CLI] Simplify the internals of `rename-symbol` without changing its behavior ([PR](https://github.com/dotnet/roslynator/pull/1867))

### Removed

- [CLI] Remove support for .NET 8 and .NET 9, which reached end of support ([PR](https://github.com/dotnet/roslynator/pull/1892))
  - The tool requires .NET 10 or later to run. Projects that target older frameworks can still be analyzed.

### Fixed

- Fix code fix for [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) to not throw when the only argument ends with a line break ([PR](https://github.com/dotnet/roslynator/pull/1882))
- Fix code fix for [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) to not move the semicolon to a new line ([PR](https://github.com/dotnet/roslynator/pull/1742) by @MattFromRVA)
- Fix analyzer [RCS1134](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1134) to not report `continue` with a label (C# 15), which can target an outer loop ([PR](https://github.com/dotnet/roslynator/pull/1890) by @gvdnikhil)
- Fix refactoring [RR0211](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0211) to keep `else if` on a single line with newer Roslyn versions ([PR](https://github.com/dotnet/roslynator/pull/1893))
- Fix analyzer [RCS1263](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1263) to not report valid type parameters on C# 15 union declarations ([PR](https://github.com/dotnet/roslynator/pull/1888) by @cbersch)
- Fix the new line code fixes ([RCS0033](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0033) and related rules) to not throw on an incomplete statement such as `var x.ToString();`, where a skipped token leaves a block that cannot be classified ([PR](https://github.com/dotnet/roslynator/pull/1878) by @Beehtrix)
- Fix refactoring [RR0189](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0189) to not remove `continue`, `break` or `return` that is not redundant ([PR](https://github.com/dotnet/roslynator/pull/1894) by @gvdnikhil)
- [CLI] Fix `rename-symbol` ignoring `--ask` and `--on-error` (`abort`, `ask`, `fix` and `skip`) ([PR](https://github.com/dotnet/roslynator/pull/1896))
- [CLI] Fix `fix` to stop when a project has compiler errors and `--ignore-compiler-errors` is not set; previously it continued unless there were more than 11 errors ([PR](https://github.com/dotnet/roslynator/pull/1897))
  - Use `--ignore-compiler-errors` or `--ignored-compiler-diagnostics` to continue despite compiler errors.
- Fix performance of [RCS1046](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1046) and [RCS1047](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1047) when either of them is disabled ([PR](https://github.com/dotnet/roslynator/pull/1898))
- [CLI] Fix exit code of `fix` command to be 1 when it stops because of compiler errors; previously it was 0 if there were no unfixed analyzer diagnostics ([PR](https://github.com/dotnet/roslynator/pull/1899))
- Fix analyzers to not skip a diagnostic that is enabled on the command line (for example `/warnaserror+:RCS1114`) but disabled in `.editorconfig` ([PR](https://github.com/dotnet/roslynator/pull/1900))
  - The command line takes precedence since Roslyn 3.9. The CLI commands `analyze` and `fix` now use the same precedence.
  - A rule that is disabled by default is now enabled when its severity is explicitly set to `default`, as in Roslyn.
- [CLI] Fix `spellcheck` command crashing on a misspelling in a raw string literal ([PR](https://github.com/dotnet/roslynator/pull/1903))

## [5.1.0] - 2026-12-13

### Added

- [Testing Framework] Add package `Roslynator.Testing.CSharp.XunitV3` for test projects that use [xunit.v3](https://xunit.net/docs/getting-started/v3/whats-new) ([PR](https://github.com/dotnet/roslynator/pull/1873))
  - It has the same API (namespace `Roslynator.Testing.CSharp.Xunit`) as `Roslynator.Testing.CSharp.Xunit`, but it depends on `xunit.v3.assert` instead of the xunit v2 `xunit.assert`, so moving a test project to xunit.v3 only requires swapping the package reference.

### Fixed

- Fix code fix for [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) to choose a better place to wrap a line (e.g. members of an anonymous object instead of splitting `a.TwoFactorEnabled`) ([PR](https://github.com/dotnet/roslynator/pull/1863))
- Fix analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) to treat the braces of an anonymous object creation like an object initializer (e.g. a lambda `f => new { ... }` passed as the only argument) ([PR](https://github.com/dotnet/roslynator/pull/1858))
- Fix analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) to not report a correctly formatted block (e.g. a lambda body, object initializer or switch expression) of the only argument in a top-level statement ([PR](https://github.com/dotnet/roslynator/pull/1858))
- Fix analyzer [RCS1013](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1013) to report predefined type names in cref member and parameter lists ([PR](https://github.com/dotnet/roslynator/pull/1864))
- Fix analyzer [RCS1141](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1141) to not report unnamed parameters of an extension block (`extension(Stream)`) ([PR](https://github.com/dotnet/roslynator/pull/1868) by @EnesKartal)
- Fix analyzer [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146) to not throw when the left operand of a comparison is a null literal (`null != x && null == x.Flag`) ([PR](https://github.com/dotnet/roslynator/pull/1862))
- Fix analyzers [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) and [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) to not report the element field of a struct marked with `[InlineArray]` ([PR](https://github.com/dotnet/roslynator/pull/1870) by @EnesKartal)
- [CLI] Fix `NullReferenceException` in `rename-symbol` when `--dry-run` is used or a rename is skipped ([PR](https://github.com/dotnet/roslynator/pull/1847))
- [CLI] Fix `rename-symbol` failing on anonymous methods without a parameter list (`delegate { }`) when renaming locals ([PR](https://github.com/dotnet/roslynator/pull/1848))

## [5.0.1] - 2026-10-04

### Fixed

- Set Visual Studio extension `InstallationTarget` to API version `[17.14,)` so Marketplace publish succeeds (VsixPub0029; API 18.0 is experimental). Installable on Visual Studio 2022 17.14+ and Visual Studio 2026 ([VS 2026 extension compatibility](https://aka.ms/vs2026extensioncompat)).
- [CLI] Reference the compiled output of referenced projects that cannot be loaded into the workspace (for example F# projects), so their types are no longer reported as missing (`CS0103`/`CS0246`) during analysis ([PR](https://github.com/dotnet/roslynator/pull/1833))
- [CLI] Fix loading of analyzers that reference `System.Composition` on the .NET 10 SDK ([PR](https://github.com/dotnet/roslynator/pull/1831))
- Fix code fix for [RCS1233](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1233) to add parentheses when the new `&&`/`||` expression is an operand of an operator with higher precedence (e.g. `a && b | c` is now fixed to `a && (b || c)`) ([PR](https://github.com/dotnet/roslynator/pull/1837))

## [5.0.0] - 2026-08-21

### Added

- Add `roslyn5.0` NuGet package flavor (`analyzers/dotnet/roslyn5.0/cs`) ([PR](https://github.com/dotnet/roslynator/pull/1787))

### Breaking

- Enable nullable annotations on `Roslynator.Common` and `Roslynator.Workspaces.Common` ([#1817](https://github.com/dotnet/roslynator/issues/1817))
  - Source-breaking for projects that compile against this surface with nullable reference types enabled.
- [Testing Framework] Lower Roslyn dependency of testing packages to 3.8.0 so that the Roslyn version is determined by the consumer's own `Microsoft.CodeAnalysis.*` reference instead of being forced to a fixed version ([PR](https://github.com/dotnet/roslynator/pull/1810))
  - `Roslynator.Testing.Common`, `Roslynator.Testing.CSharp`, `Roslynator.Testing.CSharp.Xunit` and `Roslynator.Testing.CSharp.MSTest` now depend on `Microsoft.CodeAnalysis.*` `>= 3.8.0` (previously `>= 4.14.0`).
  - `Roslynator.Testing.Common` no longer depends on `Roslynator.Core`.
  - **Action required:** a test project that previously relied on the testing framework to pull in Roslyn 4.14.0 should now add its own reference, e.g. `<PackageReference Include="Microsoft.CodeAnalysis.CSharp.Workspaces" Version="4.14.0" />`. The chosen version raises the maximum C# language version the parser can accept; test sources still parse at `CSharpParseOptions.Default` unless you set parse options / `LanguageVersion` (for example `LanguageVersion.Latest`).
  - **Action required:** a test project that used `Roslynator.Core` types via the old transitive dependency must now add an explicit `Roslynator.Core` package reference.

### Changed

- Bump Roslyn to 5.0.0 ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - CLI targets Roslyn 5.0.0
  - Solution build and tests use Roslyn 5.0.0 by default (the testing *packages* floor at 3.8.0; see Breaking)
- Replace Visual Studio 2022 extension with **Roslynator 2026** (`josefpihrt.Roslynator2026`) ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - Extension ships refactorings and compiler diagnostic code fixes; analyzers via NuGet
  - Intended install range was later corrected to API `[17.14,)` in 5.0.1 (Marketplace rejects API 18.0)
  - [Roslynator 2022](https://marketplace.visualstudio.com/items?itemName=josefpihrt.Roslynator2022) remains available as the last 4.x VSIX
- Visual Studio Code extension ships refactorings and compiler diagnostic code fixes only ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - Analyzers require Roslynator NuGet packages
  - Requires OmniSharp with Roslyn 5.x (C# extension 1.39.15+; set `dotnet.server.useOmnisharp` to `true`)

### Removed

- Remove leftover implementations of obsolete analyzers (XML descriptors remain). Enable the successor rules instead: RCS0014 → RCS0061, RCS0022 → RCS0021, RCS0038 → RCS0015, RCS0043 → RCS0020, RCS0047 → RCS0053, RCS1008/RCS1009/RCS1010/RCS1012/RCS1176/RCS1177 → RCS1264, RCS1035 → RCS1260, RCS1036 → RCS0063, RCS1038/RCS1040/RCS1041/RCS1066/RCS1072/RCS1091/RCS1106 → RCS1259, RCS1063/RCS1064/RCS1065 → RCS1252, RCS1100/RCS1101 → RCS1253, RCS1237 → RCS1254.
- Remove `SyntaxInverter` (`Roslynator.CSharp.Workspaces`). Use `SyntaxLogicalInverter`.
- Remove unused obsolete `DiagnosticCategories` constants and make the type `internal`.
- Remove unused `ROS0001`/`ROS0002` diagnostic IDs.
- Remove obsolete constructors/properties from the testing package (`DiagnosticTestData`, `CompilerDiagnosticFixTestData`, `RefactoringTestData`).
- Remove legacy config keys `roslynator.max_line_length`, `roslynator.prefix_field_identifier_with_underscore`, and `roslynator_suppress_unity_script_methods`. Use `roslynator_max_line_length`, `roslynator_prefix_field_identifier_with_underscore`, and `roslynator_unity_code_analysis.enabled`.
- [CLI] Remove obsolete command `generate-doc-root`. Use `generate-doc --root-file-path` instead.
- Remove bundled analyzers from Visual Studio extension ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - Use [Roslynator.Analyzers](https://www.nuget.org/packages/roslynator.analyzers) NuGet package for diagnostics
- Remove bundled analyzers from Visual Studio Code extension ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - Use Roslynator NuGet packages for diagnostics
- Remove `AnalyzersOptionsPage` from Visual Studio extension ([PR](https://github.com/dotnet/roslynator/pull/1787))
- Drop support for Visual Studio 2022 VSIX ([PR](https://github.com/dotnet/roslynator/pull/1787))
  - Pin last 4.x release ([Roslynator 2022](https://marketplace.visualstudio.com/items?itemName=josefpihrt.Roslynator2022)) or use NuGet packages on Visual Studio 2022

### Fixed

- Fix analyzers [RCS1263](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1263) and [RCS1139](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1139) for C# 14 extension block documentation ([PR](https://github.com/dotnet/roslynator/pull/1799))

## [4.16.1] - 2026-08-16

### Fixed

- Fix analyzer [RCS1060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1060) to not report a file that contains only multiple partial declarations of the same type ([PR](https://github.com/dotnet/roslynator/pull/1798))
- Fix analyzer [RCS1231](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1231) to not suggest `in` for `ref struct` parameters ([#1725](https://github.com/dotnet/roslynator/issues/1725)) ([PR](https://github.com/dotnet/roslynator/pull/1807))
- Fix analyzer [RCS1260](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1260) false positive for `omit_when_single_line` on multi-line object/collection initializers ([#1439](https://github.com/dotnet/roslynator/issues/1439)) ([PR](https://github.com/dotnet/roslynator/pull/1808))
- Fix analyzer [RCS0036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0036) to report blank lines between single-line declarations in records ([PR](https://github.com/dotnet/roslynator/pull/1813))
- Fix analyzer [RCS1046](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1046) to report `async void` methods without `Async` suffix ([PR](https://github.com/dotnet/roslynator/pull/1790))
- Fix analyzer [RCS1265](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1265) to not report catch clauses with a `when` filter ([PR](https://github.com/dotnet/roslynator/pull/1789))
- Fix analyzer [RCS0034](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0034) for types with a primary constructor and multiple constraint clauses ([PR](https://github.com/dotnet/roslynator/pull/1791))
- Fix analyzer [RCS1231](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1231) to not report `CancellationToken` in sync methods returning `Task` ([PR](https://github.com/dotnet/roslynator/pull/1802))
- [CLI] Fix GitLab output format to use relative paths, forward slashes, and 1-based line numbers ([PR](https://github.com/dotnet/roslynator/pull/1792))
- [CLI] Fix `generate-doc` to omit internal interfaces from type declarations and the Implements section ([PR](https://github.com/dotnet/roslynator/pull/1801))

## [4.16.0] - 2026-08-08

### Added

- [CLI] Suppress error code from Roslynator when it detects issues in code but runs successfully ([PR](https://github.com/dotnet/roslynator/pull/1756) by @mdrybak)

### Fixed

- Fix analyzer [RCS1118](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1118) to not report local variable passed as 'in' argument ([PR](https://github.com/dotnet/roslynator/pull/1782) by @NoahStolk)
- Fix analyzer [RCS1074](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1074) ([PR](https://github.com/dotnet/roslynator/pull/1768) by @cbersch)
- Fix enum contained flags check for partial matches in [RCS1258](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1258) ([PR](https://github.com/dotnet/roslynator/pull/1740) by @ovska)
- Fix analyzer [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146) ([PR](https://github.com/dotnet/roslynator/pull/1747))
- Fix analyzer [RCS1194](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1194) ([PR](https://github.com/dotnet/roslynator/pull/1733))
- Fix analyzer [RCS1060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1060) to ignore classes marked with `file` modifier ([PR](https://github.com/dotnet/roslynator/pull/1777) by @cbersch)
- Fix analyzer [RCS1231](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1231) ([PR](https://github.com/dotnet/roslynator/pull/1774) by @cbersch)
- Fix analyzer [RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246) for conditional access expressions ([PR](https://github.com/dotnet/roslynator/pull/1772 by @krajek))
- [CLI] Fix `fix` command ignoring `--include` / `--exclude` file filter ([PR](https://github.com/dotnet/roslynator/pull/1758) by @hashiiiii)
- [CLI] Fix loading of projects and solutions on .NET 10 SDK ([PR](https://github.com/dotnet/roslynator/pull/1783))

## [4.15.0] - 2025-12-14

### Added

- Add option `roslynator_null_conditional_operator.avoid_negative_boolean_comparison` ([PR](https://github.com/dotnet/roslynator/pull/1688))
  - Do not suggest to use null-conditional operator when result would be `... != true/false`
  - Applicable for [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146)

### Fixed

- Fix analyzer [RCS1172](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1172) ([PR](https://github.com/dotnet/roslynator/pull/1710))
- [CLI] Fix `loc` command ([PR](https://github.com/dotnet/roslynator/pull/1711))
- Exclude ref-field backed properties from [RCS1085](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1085) ([PR](https://github.com/dotnet/roslynator/pull/1718) by @ovska)
- [CLI] Fix `rename-symbol` scope option not being applied correctly ([PR](https://github.com/dotnet/roslynator/pull/1720) by @andrtmschkw)
- [CLI] Fix `rename-symbol` support for top-level statement ([PR](https://github.com/dotnet/roslynator/pull/1721) by @andrtmschkw)

### Changed

- Migrate to  .NET 10 (including command-line tool) ([PR](https://github.com/dotnet/roslynator/pull/1727))

## [4.14.1] - 2025-10-05

### Added

- [CLI] Add support for `slnx` files ([PR](https://github.com/dotnet/roslynator/pull/1662) by @darthtrevino)
    - Bump Roslyn to 4.14.0
    - Drop support for .NET 7 SDK

### Fixed

- Fix analyzer [RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246) ([PR](https://github.com/dotnet/roslynator/pull/1676))
- Fix analyzer [RCS1248](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1248) ([PR](https://github.com/dotnet/roslynator/pull/1677))
- Fix analyzer [RCS1203](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1203) ([PR](https://github.com/dotnet/roslynator/pull/1683))
- Fix analyzer [RCS1043](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1043) ([PR](https://github.com/dotnet/roslynator/pull/1684))
- Fix analyzer [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) ([PR](https://github.com/dotnet/roslynator/pull/1686))
    - Add unity method `OnRectTransformDimensionsChange`
- Fix analyzer [RCS1253](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1253) ([PR](https://github.com/dotnet/roslynator/pull/1687))
- Fix refactoring [Check expression for null](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0024) ([PR](https://github.com/dotnet/roslynator/pull/1682))

### Changed

- Change behavior of analyzer [RCS1206](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1206) ([PR](https://github.com/dotnet/roslynator/pull/1685))
    - The condition for option `omit_when_single_line` will be that the braces/brackets are on the same line, not just the expression in the braces/brackets

## [4.14.0] - 2025-07-26

### Added

- [CLI] Add support for GitLab analyzer reports ([PR](https://github.com/dotnet/roslynator/pull/1633))

### Fixed

- Fix analyzer [RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264) ([PR](https://github.com/dotnet/roslynator/pull/1666))
- Fix analyzer [RCS1229](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1229) ([PR](https://github.com/dotnet/roslynator/pull/1667))
- Fix analyzer [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) ([PR](https://github.com/dotnet/roslynator/pull/1652) by @aihnatiuk)
- Fix analyzer [RCS1260](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1260) ([PR](https://github.com/dotnet/roslynator/pull/1668))
- Fix analyzer [RCS1105](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1105) ([PR](https://github.com/dotnet/roslynator/pull/1669))
- Fix analyzer [RCS1260](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1260) ([PR](https://github.com/dotnet/roslynator/pull/1672))

### Changed

- Disable analyzer [RCS1036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1036) by default ([PR](https://github.com/dotnet/roslynator/pull/1671))
    - Use analyzer [RCS0063](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0063) instead

### Removed

- Remove legacy config options ([PR](https://github.com/dotnet/roslynator/pull/1304))

## [4.13.1] - 2025-02-23

### Added

- Support custom path of a test file ([PR](https://github.com/dotnet/roslynator/pull/1609))
    - It's possible to specify a directory path and/or a file name of a test file.
    - Applies to testing library (Roslynator.Testing.*).

## [4.13.0] - 2025-02-09

### Fixed

- Fix analyzer [RCS1229](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1229) ([PR](https://github.com/dotnet/roslynator/pull/1618))
- Fix analyzer [RCS1174](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1174) ([PR](https://github.com/dotnet/roslynator/pull/1619))
- Fix analyzer [RCS0010](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0010) ([PR](https://github.com/dotnet/roslynator/pull/1620))
- Fix analyzer [RCS0005](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0005) ([PR](https://github.com/dotnet/roslynator/pull/1621))

### Added

- Add analyzer "Put expression body on its own line" [RCS0062](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0062) ([PR](https://github.com/dotnet/roslynator/pull/1593) by @cbersch)
    - Affects analyzer [RCS1016](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016)
    - Affects refactoring [RR0169](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0169)

### Changed

- Move analyzer [RCS1036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1036) to Formatting.Analyzers as [RCS0063](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0063) ([PR](https://github.com/dotnet/roslynator/pull/1600))
    - Old analyzer still works but is marked as obsolete.
- Bump Roslyn to 4.12.0 ([PR](https://github.com/dotnet/roslynator/pull/1623))
    - Applies to CLI and testing library.
- Bump `Microsoft.Build.Locator` to 1.7.8 ([PR](https://github.com/dotnet/roslynator/pull/1622))

## [4.12.11] - 2025-01-28

### Added

- [CLI] Add support for .NET 9 ([PR](https://github.com/dotnet/roslynator/pull/1605))

### Fixed

- Fix refactoring 'Change accessibility' ([RR0186](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0186)) ([PR](https://github.com/dotnet/roslynator/pull/1599))
- Fix analyzer [RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264) ([PR](https://github.com/dotnet/roslynator/pull/1604))

### Changed

- Move `DiagnosticRules` and `DiagnosticIdentifiers` to `Roslynator.Common` ([PR](https://github.com/dotnet/roslynator/pull/1597))

## [4.12.10] - 2024-12-17

### Fixed

- Fix analyzer [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) ([PR](https://github.com/dotnet/roslynator/pull/1586))
- Improve code fixer for [RCS1228](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1228) ([PR](https://github.com/dotnet/roslynator/pull/1585))
- Fix diagnostic message for [RCS0032](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0032) ([PR](https://github.com/dotnet/roslynator/pull/1588))

### Changed

- Update whitespace formatting rules ([PR](https://github.com/dotnet/roslynator/pull/1576))
- Ensure that diagnostics are not reported with zero length ([PR](https://github.com/dotnet/roslynator/pull/1590))

## [4.12.9] - 2024-10-25

### Fixed

- Fix analyzer [RCS1090](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1090) ([PR](https://github.com/dotnet/roslynator/pull/1566))
- Fix analyzer [RCS1124](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1124) ([PR](https://github.com/dotnet/roslynator/pull/1572))
- [CLI] Fix command `generate-doc` ([PR](https://github.com/dotnet/roslynator/pull/1568), [PR](https://github.com/dotnet/roslynator/pull/1570))

### Changed

- Update analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([PR](https://github.com/dotnet/roslynator/pull/1653))
    - Do not suggest to change `list.FirstOrDefault(predicate)` to `list.Find(predicate)`.
      Performance gain is negligible and actually `FirstOrDefault` can be even faster on .NET 9 (see related [issue](https://github.com/dotnet/roslynator/pull/1531) for more details).

## [4.12.8] - 2024-10-11

### Fixed

- Fix analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) ([PR](https://github.com/dotnet/roslynator/pull/1547))
- Fix analyzer [RCS1223](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1223) ([PR](https://github.com/dotnet/roslynator/pull/1552))
- Fix analyzer [RCS1140](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1140) ([PR](https://github.com/dotnet/roslynator/pull/1554))
- Fix analyzer [RCS1096](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1096) ([PR](https://github.com/dotnet/roslynator/pull/1558))
- [CLI] Improve removing of unused symbols ([PR](https://github.com/dotnet/roslynator/pull/1550))
- [CLI] Fix command `generate-doc` ([PR](https://github.com/dotnet/roslynator/pull/1559))

## [4.12.7] - 2024-10-01

### Fixed

- Fix analyzer [RCS1202](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1202) ([PR](https://github.com/dotnet/roslynator/pull/1542))
- Fix analyzer [RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246) ([PR](https://github.com/dotnet/roslynator/pull/1543))
- Fix analyzer [RCS1140](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1140) ([PR](https://github.com/dotnet/roslynator/pull/1524) by @Qluxzz)
- Fix analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([PR](https://github.com/dotnet/roslynator/pull/1544))

### Changed

- Add support for duck-typed awaitables and task-like types for Task/Async-related analyzers ([PR](https://github.com/dotnet/roslynator/pull/1535) by @Govorunb)
    - Affects the following analyzers:
        - [RCS1046](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1046)
        - [RCS1047](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1047)
        - [RCS1090](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1090)
        - [RCS1174](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1174)
        - [RCS1229](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1229)
        - [RCS1261](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1261)
    - Affects refactoring [RR0209](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0209)

## [4.12.6] - 2024-09-23

### Added

- Analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) now suggests to use `Order` instead of `OrderBy` ([PR](https://github.com/dotnet/roslynator/pull/1522) by @BenjaminBrienen)

### Fixed

- Fix analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) ([PR](https://github.com/dotnet/roslynator/pull/1518))
- Fix analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) ([PR](https://github.com/dotnet/roslynator/pull/1521))
- Fix analyzer [RCS1181](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1181) ([PR](https://github.com/dotnet/roslynator/pull/1526))
- Fix analyzer [RCS0005](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0005) ([PR](https://github.com/dotnet/roslynator/pull/1533))
- Fix analyzer [RCS1181](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1181) ([PR](https://github.com/dotnet/roslynator/pull/1534))

## [4.12.5] - 2024-09-13

### Fixed

- Fix analyzer [RCS1182](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1182) ([PR](https://github.com/dotnet/roslynator/pull/1502))
- Fix analyzer [RCS1198](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1198) ([PR](https://github.com/dotnet/roslynator/pull/1501))
- Fix analyzer [RCS1214](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1214) ([PR](https://github.com/dotnet/roslynator/pull/1500))
- Fix analyzer [RCS1018](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1018) ([PR](https://github.com/dotnet/roslynator/pull/1510))
- Fix analyzer [RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264) ([PR](https://github.com/dotnet/roslynator/pull/1511))
- Fix analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) ([PR](https://github.com/dotnet/roslynator/pull/1512))
- Fix analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) ([PR](https://github.com/dotnet/roslynator/pull/1514))

### Changed

- Bump Roslyn to 4.11.0 ([PR](https://github.com/dotnet/roslynator/pull/1483))
    - Applies to CLI and testing library.

### Removed

- [CLI] Remove support for .NET SDK 6 ([PR](https://github.com/dotnet/roslynator/pull/1483))

## [4.12.4] - 2024-06-01

### Fixed

- Fix analyzer [RCS1108](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1108) ([PR](https://github.com/dotnet/roslynator/pull/1469))
- Fix analyzer [RCS1201](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1201) ([PR](https://github.com/dotnet/roslynator/pull/1470))
- Fix analyzer [RCS0012](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0012) ([PR](https://github.com/dotnet/roslynator/pull/1472))
- [CLI] Fix duplicate analyzers ([PR](https://github.com/dotnet/roslynator/pull/1477))

## [4.12.3] - 2024-05-10

### Fixed

- Fix analyzer [RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246) ([PR](https://github.com/dotnet/roslynator/pull/1460))
- Fix analyzer [RCS1085](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1085) ([PR](https://github.com/dotnet/roslynator/pull/1461))
- Fix analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([PR](https://github.com/dotnet/roslynator/pull/1463))
- [CLI] Fix `roslynator analyze --include/--exclude` ([PR](https://github.com/dotnet/roslynator/pull/1459))
- Fix analyzer [RCS0036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0036) ([PR](https://github.com/dotnet/roslynator/pull/1466))

## [4.12.2] - 2024-04-23

### Fixed

- [CLI] Fix loading of `slnf` files ([PR](https://github.com/dotnet/roslynator/pull/1447))
- [CLI] Fix `--severity-level` ([PR](https://github.com/dotnet/roslynator/pull/1449))
- Fix analyzer [RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246) ([PR](https://github.com/dotnet/roslynator/pull/1451))

## [4.12.1] - 2024-04-15

### Changed

- [CLI] Bump Roslyn to 4.9.2 ([PR](https://github.com/dotnet/roslynator/pull/1441))
- Convert `Last()` to `[]` ([RCS1246](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1246)) ([PR](https://github.com/dotnet/roslynator/pull/1436))

### Fixed

- Fix analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([PR](https://github.com/dotnet/roslynator/pull/1428))
- Fix export of `ILanguageService` ([PR](https://github.com/dotnet/roslynator/pull/1442))

## [4.12.0] - 2024-03-19

### Added

- Add analyzer "Simplify numeric comparison" [RCS1268](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1268) ([PR](https://github.com/dotnet/roslynator/pull/1405) by @jakubreznak)

### Fixed

- Fix analyzer [RCS1267](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1267) ([PR](https://github.com/dotnet/roslynator/pull/1412))
- Fix "Unknown value 'Default'" exception ([PR](https://github.com/dotnet/roslynator/pull/1411))
- Fix name of `UnityEngine.SerializeField` attribute ([PR](https://github.com/dotnet/roslynator/pull/1419))
- Fix analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([PR](https://github.com/dotnet/roslynator/pull/1421))

## [4.11.0] - 2024-02-19

### Added

- Add analyzer "Use raw string literal" [RCS1266](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1266) ([PR](https://github.com/dotnet/roslynator/pull/1375))
- Add analyzer "Convert 'string.Concat' to interpolated string" [RCS1267](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1267) ([PR](https://github.com/dotnet/roslynator/pull/1379))
- Simplify LINQ query [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/1077) ([PR](https://github.com/dotnet/roslynator/pull/1384))
  - `items.Select(selector).Average()` => `items.Average(selector)`
  - `items.Select(selector).Sum()` => `items.Sum(selector)`

### Fixed

- Fix analyzer [RCS0049](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0049) ([PR](https://github.com/dotnet/roslynator/pull/1386))
- Fix analyzer [RCS1159](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1159) ([PR](https://github.com/dotnet/roslynator/pull/1390))
- Fix analyzer [RCS1019](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1019) ([PR](https://github.com/dotnet/roslynator/pull/1402))
- Fix analyzer [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) ([PR](https://github.com/dotnet/roslynator/pull/1403), [PR](https://github.com/dotnet/roslynator/pull/1404))
- Fix code fix for [CS8600](https://josefpihrt.github.io/docs/roslynator/fixes/CS8600) changing the wrong type when casts or `var` are involved ([PR](https://github.com/dotnet/roslynator/pull/1393) by @jroessel)
- Fix Roslyn multi-targeting ([PR](https://github.com/dotnet/roslynator/pull/1407))

## [4.10.0] - 2024-01-24

### Added

- Publish NuGet packages that provide [refactorings](https://www.nuget.org/packages/roslynator.refactorings) and [code fixes for compiler diagnostics](https://www.nuget.org/packages/roslynator.codefixes) ([PR](https://github.com/dotnet/roslynator/pull/1358))
  - These packages are recommended to be used in an environment where Roslynator IDE extension cannot be used, e.g. VS Code + C# Dev Kit (see related [issue](https://github.com/dotnet/vscode-csharp/issues/6790))
- Add analyzer "Remove redundant catch block" [RCS1265](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1265) ([PR](https://github.com/dotnet/roslynator/pull/1364) by @jakubreznak)
- [CLI] Spellcheck file names ([PR](https://github.com/dotnet/roslynator/pull/1368))
  - `roslynator spellcheck --scope file-name` 

### Changed

- Update analyzer [RCS1197](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1197) ([PR](https://github.com/dotnet/roslynator/pull/1370))
  - Do not report interpolated string and string concatenation 

### Fixed

- Fix analyzer [RCS1055](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1055) ([PR](https://github.com/dotnet/roslynator/pull/1361))
- Fix analyzer [RCS1261](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1261) ([PR](https://github.com/dotnet/roslynator/pull/1374))
- Fix analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) ([PR](https://github.com/dotnet/roslynator/pull/1373))
- Fix analyzer [RCS1211](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1211) ([PR](https://github.com/dotnet/roslynator/pull/1377))
- Fix analyzer [RCS0061](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0061) ([PR](https://github.com/dotnet/roslynator/pull/1376))

## [4.9.0] - 2024-01-10

### Added

- Add support for Unity ([PR](https://github.com/dotnet/roslynator/pull/1349))
  - [Unity uses Roslyn 3.8](https://docs.unity3d.com/Manual/roslyn-analyzers.html) and this version is now supported by Roslynator NuGet packages with analyzers (Roslynator.Analyzers etc.)

### Fixed

- Fix analyzer [RCS0034](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0034) ([PR](https://github.com/dotnet/roslynator/pull/1351))
- Fix analyzer [RCS0023](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0023) ([PR](https://github.com/dotnet/roslynator/pull/1352))
- Fix analyzer [RCS1014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014) ([PR](https://github.com/dotnet/roslynator/pull/1350))

## [4.8.0] - 2024-01-02

### Added

- Add analyzer "Add/remove blank line between switch sections" ([RCS0061](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0061)) ([PR](https://github.com/dotnet/roslynator/pull/1302))
  - Option (required): `roslynator_blank_line_between_switch_sections = include|omit|omit_after_block`
  - Make analyzer [RCS0014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0014) obsolete
- Add analyzer "Declare explicit/implicit type" ([RCS1264](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1264)) ([PR](https://github.com/dotnet/roslynator/pull/1335))
  - Required option: `roslynator_use_var = always | never | when_type_is_obvious`
  - This analyzer consolidates following analyzers (which are made obsolete):
    - [RCS1008](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1008)
    - [RCS1009](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1009)
    - [RCS1010](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1010)
    - [RCS1012](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1012)
    - [RCS1176](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1176)
    - [RCS1177](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1177)
- Add code fix "Declare as nullable" ([PR](https://github.com/dotnet/roslynator/pull/1333))
  - Applicable to: `CS8600`, `CS8610`, `CS8765` and `CS8767`
- Add option `roslynator_use_collection_expression = true|false` ([PR](https://github.com/dotnet/roslynator/pull/1325))
  - Applicable to [RCS1014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014) and [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250)

### Changed

- Replace type declaration's empty braces with semicolon ([RCS1251](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1251) ([PR](https://github.com/dotnet/roslynator/pull/1323), [PR](https://github.com/dotnet/roslynator/pull/1327))
- [TestFramework] Bump `MSTest.TestFramework` to `3.1.1` ([PR](https://github.com/dotnet/roslynator/pull/1332))
- [TestFramework] Bump `xunit.assert` to `2.6.2` ([PR](https://github.com/dotnet/roslynator/pull/1332))
- Bump Roslyn to 4.7.0 ([PR](https://github.com/dotnet/roslynator/pull/1325))

### Fixed

- Fix analyzer [RCS1262](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1262) ([PR](https://github.com/dotnet/roslynator/pull/1339))
- Fix analyzer [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) ([PR](https://github.com/dotnet/roslynator/pull/1343))

## [4.7.0] - 2023-12-03

### Added

- Add analyzer "Dispose resource asynchronously" ([RCS1261](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1261)) ([PR](https://github.com/dotnet/roslynator/pull/1285))
- Add analyzer "Unnecessary raw string literal" ([RCS1262](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1262)) ([PR](https://github.com/dotnet/roslynator/pull/1293))
- Add analyzer "Invalid reference in a documentation comment" ([RCS1263](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1263)) ([PR](https://github.com/dotnet/roslynator/pull/1295))

### Changed

- Improve refactoring "Remove comment" [RR0098](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0098) ([PR](https://github.com/dotnet/roslynator/pull/1284))
- Remove trailing dot from analyzer's title ([PR](https://github.com/dotnet/roslynator/pull/1298))
- Group code fix "Change accessibility to ..." ([PR](https://github.com/dotnet/roslynator/pull/1305))
- [CLI] Bump Roslyn to 4.8.0 ([PR](https://github.com/dotnet/roslynator/pull/1307)).
- Group refactoring "Remove members above/below" ([PR](https://github.com/dotnet/roslynator/pull/1308))
- Rename analyzers ([PR](https://github.com/dotnet/roslynator/pull/1314))
  - "Add new line before embedded statement" -> "Put embedded statement on its own line" ([RCS0030](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0030))
  - "Add new line before statement" -> "Put statement on its own line" ([RCS0033](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0033))
- Group refactoring "Wrap in ..." ([PR](https://github.com/dotnet/roslynator/pull/1317))

### Fixed

- Fix analyzer [RCS1124](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1124) ([PR](https://github.com/dotnet/roslynator/pull/1279))
- Fix analyzer [RCS0058](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0058) ([PR](https://github.com/dotnet/roslynator/pull/1281))
- Fix analyzer [RCS1163](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1163) ([PR](https://github.com/dotnet/roslynator/pull/1280))
- Fix analyzer [RCS1203](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1203) ([PR](https://github.com/dotnet/roslynator/pull/1282))
- Fix analyzer [RCS1046](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1046) ([PR](https://github.com/dotnet/roslynator/pull/1283))
- Fix analyzer [RCS1158](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1158) ([PR](https://github.com/dotnet/roslynator/pull/1288))
- Fix analyzer [RCS1032](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1032) ([PR](https://github.com/dotnet/roslynator/pull/1289))
- Fix analyzer [RCS1176](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1176) ([PR](https://github.com/dotnet/roslynator/pull/1291))
- Fix analyzer [RCS1197](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1197) ([PR](https://github.com/dotnet/roslynator/pull/1166))
- Fix analyzer [RCS1093](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1093) ([PR](https://github.com/dotnet/roslynator/pull/1296))
- [Testing] Detect nested code actions ([PR](https://github.com/dotnet/roslynator/pull/1305))

## [4.6.4] - 2023-11-24

## [4.6.3] - 2023-11-23

### Added

- [CLI] Add command `find-symbol` ([PR](https://github.com/dotnet/roslynator/pull/1255))
  - This command can be used not only to find symbols but also to find unused symbols and optionally remove them.
  - Example: `roslynator find-symbol --symbol-kind type --visibility internal private --unused --remove`

### Changed

- Bump Roslyn to 4.6.0 ([PR](https://github.com/dotnet/roslynator/pull/1248)).
- [CLI] Add support for .NET 8 ([PR](https://github.com/josefpihrt/roslynator/pull/1251)).

### Fixed

- Fix analyzer [RCS1228](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1228) ([PR](https://github.com/dotnet/roslynator/pull/1249))
- Fix analyzer [RCS1213](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1213) ([PR](https://github.com/dotnet/roslynator/pull/1254))
- Fix analyzer [RCS1055](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1055) ([PR](https://github.com/dotnet/roslynator/pull/1253))
- Fix analyzer [RCS1196](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1196) ([PR](https://github.com/dotnet/roslynator/pull/1235))
- Fix analyzer [RCS1257](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1257) ([PR](https://github.com/dotnet/roslynator/pull/1264))
- Fix analyzer [RCS1259](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1259) ([PR](https://github.com/dotnet/roslynator/pull/1268))
- [CLI] Fix reading of non-existent redirected input on git bash ([PR](https://github.com/dotnet/roslynator/pull/1265), [PR](https://github.com/dotnet/roslynator/pull/1274), [PR](https://github.com/dotnet/roslynator/pull/1275))
- [CLI] Fix exit code for `roslynator --version` ([PR](https://github.com/dotnet/roslynator/pull/1273))

## [4.6.2] - 2023-11-10

### Added

- [CLI] Add note to docs that Roslynator CLI does not contain any analyzers itself ([PR](https://github.com/dotnet/roslynator/pull/1241))

### Fixed

- Fix [RCS1234](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1234) ([PR](https://github.com/dotnet/roslynator/pull/1233))
- Fix refactoring [Inline method](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0062) ([PR](https://github.com/dotnet/roslynator/pull/1234))
- [CLI] Fix globbing ([PR](https://github.com/dotnet/roslynator/pull/1238))
- [CLI] Remove assembly resolving ([PR](https://github.com/dotnet/roslynator/pull/1237))

## [4.6.1] - 2023-10-23

### Fixed

- Fix [RCS1197](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1197) ([PR](https://github.com/dotnet/roslynator/pull/1226)).

## [4.6.0] - 2023-10-18

### Added

- Add social card ([PR](https://github.com/dotnet/roslynator/pull/1212)).
- Add nullable annotation to public API ([PR](https://github.com/dotnet/roslynator/pull/1198)).
- Add refactoring "Remove directive (including content)" ([PR](https://github.com/dotnet/roslynator/pull/1224)).

### Changed

- Update logo ([PR](https://github.com/dotnet/roslynator/pull/1208), [PR](https://github.com/dotnet/roslynator/pull/1210)).
- Migrate to .NET Foundation ([PR](https://github.com/dotnet/roslynator/pull/1206), [PR](https://github.com/dotnet/roslynator/pull/1207), [PR](https://github.com/dotnet/roslynator/pull/1219)).
- Bump Roslyn to 4.7.0 ([PR](https://github.com/dotnet/roslynator/pull/1218)).
  - Applies to CLI and testing library. 
- Bump Microsoft.Build.Locator to 1.6.1 ([PR](https://github.com/dotnet/roslynator/pull/1194))
- Improve testing framework ([PR](https://github.com/dotnet/roslynator/pull/1214))
  - Add methods to `DiagnosticVerifier`, `RefactoringVerifier` and `CompilerDiagnosticFixVerifier`.
  - Add property `DiagnosticVerifier.Descriptor` (BREAKING CHANGE).
  - Add property `CompilerDiagnosticFixVerifier.DiagnosticId` (BREAKING CHANGE).
  - Make property `DiagnosticTestData.Descriptor` obsolete.
  - Make property `CompilerDiagnosticFixTestData.DiagnosticId` obsolete.

### Fixed

- Fix [RCS1164](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1164) ([PR](https://github.com/dotnet/roslynator/pull/1196)).
- Fix [RCS1241](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1241) ([PR](https://github.com/dotnet/roslynator/pull/1197)).
- Fix [RCS1250](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1250) ([PR](https://github.com/dotnet/roslynator/pull/1205)).
- [CLI] Fix globbing ([PR](https://github.com/dotnet/roslynator/pull/1215)).
- [CLI] Fix generation of root file ([PR](https://github.com/dotnet/roslynator/pull/1221)).

## [4.5.0] - 2023-08-27

### Added

- Add SECURITY.md ([PR](https://github.com/dotnet/roslynator/pull/1147))
- Add custom FixAllProvider for [RCS1014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014) ([PR](https://github.com/dotnet/roslynator/pull/1070)).
- Add more cases to [RCS1097](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1097) ([PR](https://github.com/dotnet/roslynator/pull/1160)).
- Add analyzer "Use enum field explicitly" ([RCS1257](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1257)) ([PR](https://github.com/dotnet/roslynator/pull/889)).
  - Enabled by default.
- Add analyzer "Unnecessary enum flag" [RCS1258](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1258) ([PR](https://github.com/dotnet/roslynator/pull/886)).
  - Enabled by default.
- Make `Roslynator.Rename.SymbolRenamer` public ([PR](https://github.com/dotnet/roslynator/pull/1161))
- Analyzer 'Remove empty syntax' ([RCS1259](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1259)) ([PR](https://github.com/dotnet/roslynator/pull/913)).
  - This analyzer replaces following analyzers:
    - Remove empty statement ([RCS1038](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1038))
    - Remove empty 'else' clause ([RCS1040](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1040))
    - Remove empty object initializer ([RCS1041](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1041))
    - Remove empty 'finally' clause ([RCS1066](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1066))
    - Remove empty namespace declaration ([RCS1072](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1072))
    - Remove empty region directive ([RCS1091](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1091))
    - Remove empty destructor ([RCS1106](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1106))
- [CLI] Add glob pattern matching (`--include` or/and `--exclude`) ([PR](https://github.com/dotnet/roslynator/pull/1178), [PR](https://github.com/dotnet/roslynator/pull/1183)).
- Add analyzer "Include/omit trailing comma" ([RCS1256](https://github.com/dotnet/roslynator/blob/main/docs/analyzers/RCS1256.md)) ([PR](https://github.com/dotnet/roslynator/pull/931)).
  - Required option: `roslynator_trailing_comma_style = include|omit|omit_when_single_line`
  - Not enabled by default

### Changed

- [CLI] Open help in web browser when running command `roslynator help <COMMAND>` ([PR](https://github.com/dotnet/roslynator/pull/1179))

### Fixed

- Fix [RCS1187](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1187) ([PR](https://github.com/dotnet/roslynator/pull/1150)).
- Fix [RCS1056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1056) ([PR](https://github.com/dotnet/roslynator/pull/1154)).
- Fix [RCS1208](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1208) ([PR](https://github.com/dotnet/roslynator/pull/1153)).
- Fix [RCS1043](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1043) ([PR](https://github.com/dotnet/roslynator/pull/1176)).
- [CLI] Fix exit code of `spellcheck` command ([PR](https://github.com/dotnet/roslynator/pull/1177)).
- Improve indentation analysis ([PR](https://github.com/dotnet/roslynator/pull/1188)).

## [4.4.0] - 2023-08-01

### Added

- Add GitHub workflow ([#1112](https://github.com/josefpihrt/roslynator/pull/1112))

### Changed

- [CLI] Bump Roslyn to 4.6.0 ([#1106](https://github.com/josefpihrt/roslynator/pull/1106)).
- Bump Roslyn to 4.4.0 ([#1116](https://github.com/josefpihrt/roslynator/pull/1116)).
- Migrate documentation to [Docusaurus](https://josefpihrt.github.io/docs/roslynator) ([#922](https://github.com/josefpihrt/roslynator/pull/922)).
- [Testing Framework] Bump Roslyn to 4.6.0 ([#1144](https://github.com/josefpihrt/roslynator/pull/1144)).

### Fixed

- Fix [RCS1016](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016) ([#1090](https://github.com/josefpihrt/roslynator/pull/1090)).
- Improve inversion of logical expressions to handling additional cases ([#1086](https://github.com/josefpihrt/roslynator/pull/1086)).
- Fix [RCS1084](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1084) ([#1085](https://github.com/josefpihrt/roslynator/pull/1085)).
- Fix [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) ([#1092](https://github.com/JosefPihrt/Roslynator/pull/1092)).
- Recognize more shapes of IAsyncEnumerable as being Async ([RCS1047](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1047)) ([#1084](https://github.com/josefpihrt/roslynator/pull/1084)).
- Fix [RCS1197](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1197) ([#1093](https://github.com/JosefPihrt/Roslynator/pull/1093)).
- Fix [RCS1056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1056) ([#1096](https://github.com/JosefPihrt/Roslynator/pull/1096)).
- Fix [RCS1216](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1216) ([#1094](https://github.com/JosefPihrt/Roslynator/pull/1094)).
- Fix [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146) ([#1098](https://github.com/JosefPihrt/Roslynator/pull/1098)).
- Fix [RCS1154](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1154) ([#1105](https://github.com/JosefPihrt/Roslynator/pull/1105)).
- Fix [RCS1211](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1211) ([#1095](https://github.com/JosefPihrt/Roslynator/pull/1095)).
- Fix [RCS0005](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0005) ([#1114](https://github.com/JosefPihrt/Roslynator/pull/1114)).
- Fix [RCS1176](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1176) ([#1122](https://github.com/JosefPihrt/Roslynator/pull/1122), [#1140](https://github.com/JosefPihrt/Roslynator/pull/1140)).
- Fix [RCS1085](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1085) ([#1120](https://github.com/josefpihrt/roslynator/pull/1120)).
- Fix [RCS1208](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1208) ([#1119](https://github.com/JosefPihrt/Roslynator/pull/1119)).
- [CLI] Fix member full declaration in generated documentation (command `generate-doc`) ([#1130](https://github.com/josefpihrt/roslynator/pull/1130)).
  - Append `?` to nullable reference types.
- Fix [RCS1179](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1179) ([#1129](https://github.com/JosefPihrt/Roslynator/pull/1129)).
- Fix [RCS0060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0060) ([#1139](https://github.com/JosefPihrt/Roslynator/pull/1139)).

## [4.3.0] - 2023-04-24

### Changed

- [CLI] Bump Roslyn to 4.5.0 ([#1043](https://github.com/josefpihrt/roslynator/pull/1043)).
- [CLI] Downgrade version of Microsoft.Build.Locator from 1.5.5 to 1.4.1 ([#1079](https://github.com/JosefPihrt/Roslynator/pull/1079))

### Fixed

- Fix [RCS1084](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1084) ([#1006](https://github.com/josefpihrt/roslynator/pull/1006)).
- Fix [RCS1244](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1244) ([#1007](https://github.com/josefpihrt/roslynator/pull/1007)).
- [CLI] Add nullable reference type modifier when creating a list of symbols (`list-symbols` command) ([#1013](https://github.com/josefpihrt/roslynator/pull/1013)).
- Add/remove blank line after file scoped namespace declaration ([RCS0060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0060)) ([#1014](https://github.com/josefpihrt/roslynator/pull/1014)).
- Do not remove overriding member in record ([RCS1132](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1132)) ([#1015](https://github.com/josefpihrt/roslynator/pull/1015)).
- Do not remove parameterless empty constructor in a struct with field initializers ([RCS1074](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1074)) ([#1021](https://github.com/josefpihrt/roslynator/pull/1021)).
- Do not suggest to use generic event handler ([RCS1159](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1159)) ([#1022](https://github.com/josefpihrt/roslynator/pull/1022)).
- Fix ([RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077)) ([#1023](https://github.com/josefpihrt/roslynator/pull/1023)).
- Fix ([RCS1097](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1097)) ([#1037](https://github.com/JosefPihrt/Roslynator/pull/1037) by @jamesHargreaves12).
- Do not report ([RCS1170](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1170)) when `Microsoft.AspNetCore.Components.InjectAttribute` is used ([#1046](https://github.com/JosefPihrt/Roslynator/pull/1046)).
- Fix ([RCS1235](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1235)) ([#1047](https://github.com/JosefPihrt/Roslynator/pull/1047)).
- Fix ([RCS1206](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1206)) ([#1049](https://github.com/JosefPihrt/Roslynator/pull/1049)).
- Prevent possible recursion in ([RCS1235](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1235)) ([#1054](https://github.com/JosefPihrt/Roslynator/pull/1054)).
- Fix ([RCS1223](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1223)) ([#1051](https://github.com/JosefPihrt/Roslynator/pull/1051) by @jamesHargreaves12).
- Do not remove braces in the cases where there are overlapping local variables. ([RCS1031](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1031), [RCS1211](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1211), [RCS1208](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1208), [RCS1061](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1061)) ([#1039](https://github.com/JosefPihrt/Roslynator/pull/1039), [#1062](https://github.com/JosefPihrt/Roslynator/pull/1062) by @jamesHargreaves12).
- [CLI] Analyze command does not create the XML output file and returns incorrect exit code when only compiler diagnostics are reported ([#1056](https://github.com/JosefPihrt/Roslynator/pull/1056) by @PeterKaszab).
- [CLI] Fix exit code when multiple projects are processed ([#1061](https://github.com/JosefPihrt/Roslynator/pull/1061) by @PeterKaszab).
- Fix code fix for CS0164 ([#1031](https://github.com/JosefPihrt/Roslynator/pull/1031) by @jamesHargreaves12).
- Do not report `System.Windows.DependencyPropertyChangedEventArgs` as unused parameter ([RCS1163](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1163)) ([#1068](https://github.com/JosefPihrt/Roslynator/pull/1068)).
- Fix ([RCS1032](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1032)) ([#1064](https://github.com/JosefPihrt/Roslynator/pull/1064) by @jamesHargreaves12).
- Update processing of .globalconfig file to prioritize file-specific diagnostic severities over global diagnostic severities ([#1066](https://github.com/JosefPihrt/Roslynator/pull/1066/files) by @jamesHargreaves12).
- Fix RCS1009 to handles discard designations ([#1063](https://github.com/JosefPihrt/Roslynator/pull/1063/files) by @jamesHargreaves12).
- [CLI] Fix number of formatted documents, file banners added ([#1072](https://github.com/JosefPihrt/Roslynator/pull/1072)).
- Improve support for coalesce expressions in code fixes that require computing the logical inversion of an expression, such as [RCS1208](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1208) ([#1069](https://github.com/JosefPihrt/Roslynator/pull/1069) by @jamesHargreaves12).

## [4.2.0] - 2022-11-27

### Added

- Add Arm64 VS 2022 extension support ([#990](https://github.com/JosefPihrt/Roslynator/pull/990) by @snickler).
- Add analyzer "Add/remove blank line after file scoped namespace declaration" ([RCS0060](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0060)) ([#993](https://github.com/josefpihrt/roslynator/pull/993)).
  - Required option: `roslynator_blank_line_after_file_scoped_namespace_declaration = true|false`
  - Not enabled by default.
- Add analyzer "Simplify argument null check" ([RCS1255](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1255)) ([#994](https://github.com/JosefPihrt/Roslynator/pull/994)).
  - Use `ArgumentNullException.ThrowIfNull` instead of `if` null check.
  - Not enabled by default.
- Add analyzer "Invalid argument null check" ([RCS1256](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1256)) ([#888](https://github.com/JosefPihrt/Roslynator/pull/888)).
  - This analyzer reports null checks of arguments that are:
    - annotated as nullable reference type.
    - optional and its default value is `null`.
- Add package `Roslynator.Testing.CSharp.MSTest` ([#997](https://github.com/JosefPihrt/Roslynator/pull/997)).

### Changed

- Disable [RCS1080](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1080) by default ([#980](https://github.com/josefpihrt/roslynator/pull/980)).
- [CLI] Bump Roslyn to 4.4.0 ([#998](https://github.com/josefpihrt/roslynator/pull/998)).
- [CLI] Add support for .NET 7 and remove support for .NET 5 ([#985](https://github.com/josefpihrt/roslynator/pull/985)).

### Fixed

- Fix [RCS1080](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1080) when collection is derived from `List<T>` ([#986](https://github.com/josefpihrt/roslynator/pull/986)).
- Fix retrieving of trusted platform assemblies - separator differs by OS ([#987](https://github.com/josefpihrt/roslynator/pull/987)).
- Fix refactoring ([RR0014](https://josefpihrt.github.io/docs/roslynator/analyzers/RR0014)) ([#988](https://github.com/josefpihrt/roslynator/pull/988)).
- Fix refactoring ([RR0180](https://josefpihrt.github.io/docs/roslynator/analyzers/RR0180)) ([#988](https://github.com/josefpihrt/roslynator/pull/988)).
- Recognize `ArgumentNullException.ThrowIfNull` ([RCS1227](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1227)) ([#992](https://github.com/josefpihrt/roslynator/pull/992)).
- Detect pattern matching in [RCS1146](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1146) ([#999](https://github.com/josefpihrt/roslynator/pull/999)).
- Handle `using` directive that starts with `global::` [RCS0015](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0015) ([#1000](https://github.com/josefpihrt/roslynator/pull/1000)).
- [VS Extension] Reference all assemblies as 'Analyzer' and 'MefComponent' in vsix manifest ([#1002](https://github.com/josefpihrt/roslynator/pull/1002)).
  - Fixes `AD0001` with `System.IO.FileNotFoundException` on Visual Studio 17.4 and later.

## [4.1.2] - 2022-10-31

### Added

- Convert more syntax to implicit object creation (RCS1250) ([#910](https://github.com/josefpihrt/roslynator/pull/910)).
- Add code fix for CS0037 ([#929](https://github.com/josefpihrt/roslynator/pull/929)).
- [CLI] Generate reference documentation that can be published with Docusaurus ([#918](https://github.com/josefpihrt/roslynator/pull/918)).
  - `roslynator generate-doc --host docusaurus`
- [CLI] Generate reference documentation that can be published with Sphinx ([#961](https://github.com/josefpihrt/roslynator/pull/961)).
  - `roslynator generate-doc --host sphinx`
- [CLI] Basic support for `<inheritdoc />` when generating documentation (`generate-doc` command) ([#972](https://github.com/josefpihrt/roslynator/pull/972)).
- [CLI] Add option `ignored-title-parts` (`generate-doc` command) ([#975](https://github.com/josefpihrt/roslynator/pull/975)).

### Changed

- Rename default branch to `main`.
- Format changelog according to 'Keep a Changelog' ([#915](https://github.com/josefpihrt/roslynator/pull/915)).
- [CLI] Improve release build of command-line tool ([#912](https://github.com/josefpihrt/roslynator/pull/912)).
- Do not sort properties in an initializer ([RR0216](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0216)).
- [CLI] Bump Roslyn to 4.3.1 ([#969](https://github.com/josefpihrt/roslynator/pull/969)).
- [CLI] Bump Microsoft.Build.Locator to 1.5.5 ([#969](https://github.com/josefpihrt/roslynator/pull/969)).

### Fixed

- [CLI] Fix filtering of projects (relates to `--projects` or `--ignored-projects` parameter) ([#914](https://github.com/josefpihrt/roslynator/pull/914)).
- Refactoring "Add using directive" (RR0014) now works when file-scoped namespace is used ([#932](https://github.com/josefpihrt/roslynator/pull/932)).
- Add parentheses if necessary in a code fix for [RCS1197](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1197) ([#928](https://github.com/josefpihrt/roslynator/pull/928) by @karl-sjogren).
- Do not simplify default expression if it would change semantics ([RCS1244](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1244)) ([#939](https://github.com/josefpihrt/roslynator/pull/939)).
- Fix NullReferenceException in [RCS1198](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1198) ([#940](https://github.com/josefpihrt/roslynator/pull/940).
- Order named arguments even if optional arguments are not specified [RCS1205](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1205) ([#941](https://github.com/josefpihrt/roslynator/pull/941)), ([#965](https://github.com/josefpihrt/roslynator/pull/965)).
- Prefix identifier with `@` if necessary ([RCS1220](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1220)) ([#943](https://github.com/josefpihrt/roslynator/pull/943)).
- Do not suggest to make local variable a const when it is used in ref extension method ([RCS1118](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1118)) ([#948](https://github.com/josefpihrt/roslynator/pull/948)).
- Fix formatting of argument list ([#952](https://github.com/josefpihrt/roslynator/pull/952)).
- Do not remove async/await when 'using declaration' is used ([#953](https://github.com/josefpihrt/roslynator/pull/953)).
- Convert if-else to return statement when pattern matching is used ([RCS1073](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1073)) ([#956](https://github.com/josefpihrt/roslynator/pull/956)).
- [CLI] Include compiler diagnostics in the xml output file of the `roslynator analyze` command ([#964](https://github.com/JosefPihrt/Roslynator/pull/964) by @PeterKaszab).
- Do not simplify 'default' expression if the type is inferred ([RCS1244](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1244)) ([#966](https://github.com/josefpihrt/roslynator/pull/966)).
- Use explicit type from lambda expression ([RCS1008](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1008)) ([#967](https://github.com/josefpihrt/roslynator/pull/967).
- Do not remove constructor if it is decorated with 'UsedImplicitlyAttribute' ([RCS1074](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1074)) ([#968](https://github.com/josefpihrt/roslynator/pull/968)).
- Detect argument null check in the form of `ArgumentNullException.ThrowIfNull` ([RR0025](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0025), [RCS1227](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1227)) ([#974](https://github.com/josefpihrt/roslynator/pull/974)).
- Do not make generic class static if it's inherited ([RCS1102](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1102)) ([#978](https://github.com/josefpihrt/roslynator/pull/978)).

-----
<!-- Content below does not adhere to 'Keep a Changelog' format -->

## 4.1.1 (2022-05-29)

* Bug fixes

## 4.1.0 (2022-03-29)

* Add analyzer [RCS1254](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1254) (Normalize format of enum flag value)
* Add analyzer [RCS1253](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1253) (Format documentation comment summary)
* Add analyzer [RCS1252](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1252) (Normalize usage of infinite loop)
* Add analyzer [RCS1251](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1251) (Remove unnecessary braces from record declaration)
* Add refactoring [Deconstruct foreach variable (RR0217)](https://josefpihrt.github.io/docs/roslynator/refactorings/RR0217)
* Add code fix for CS8602, CS8604
* Add suggestion to call AddRange instead of Add (RCS1235)
* Put back refactoring "Split local declaration and assignment" (RR0194) ([issue](https://github.com/JosefPihrt/Roslynator/issues/881))
* Adopt activation events in VS Code extension ([issue](https://github.com/JosefPihrt/Roslynator/issues/883)) (thanks to [ProphetLamb](https://github.com/ProphetLamb))
* Fix: Get config value from global AnalyzerConfig if available ([issue](https://github.com/JosefPihrt/Roslynator/issues/884))
* Fix: Do not suggest using null-forgiving operator for parameter default value (CS8625)
* Fix: Check if equality operator is overloaded (RCS1171)
* Fix: Do not remove field initialization in struct with constructor(s) (RCS1129)

## 4.0.3 (2022-01-29)

* Fixed release for VS Code

## 4.0.2 (2022-01-29)

* Disable analyzer ROS003 by default ([commit](https://github.com/JosefPihrt/Roslynator/commit/9c562921b6ae4eb46e1cfe252282e6b2ad520ca6))
* Analyzers that require option to be set should be disabled by default (RCS1018, RCS1096, RCS1250) ([commit](https://github.com/JosefPihrt/Roslynator/commit/de374858f9d8120a6f6d705ad685101ed1bab699))

### Bug fixes

* Fix analyzer [RCS1014](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014) (Use explicitly/implicitly typed array) ([commit](https://github.com/JosefPihrt/Roslynator/commit/004a83756b9fbcf117710d7afb6bab964a59f1be))
* Fix analyzer [RCS1016](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016) (Use block body or expression body) ([commit](https://github.com/JosefPihrt/Roslynator/commit/8c633e966f2706d3888fd942dd186d066d440ac0))
* Fix refactoring AddUsingDirective (RR0013) ([commit](https://github.com/JosefPihrt/Roslynator/commit/199787bdf921aeeecd69d9a118bbb86419bce81a))
* Propagate some options from .roslynatorconfig ([commit](https://github.com/JosefPihrt/Roslynator/commit/a619ebf285d1de77941a9c4a5fce46bb19485d3a))
* Enable ROS analyzers to be set from .roslynatorconfig ([commit](https://github.com/JosefPihrt/Roslynator/commit/a4c0ad8fb60d694cc7d2546016d742547f1d585b))
* Files generated with source generators have relative paths ([commit](https://github.com/JosefPihrt/Roslynator/commit/cec55ab23404a11f4fe332a3568ab87a4016e55b))

## 4.0.1 (2022-01-21)

* Bug fixes

## 4.0.0 (2022-01-16)

* Bump Roslyn version to 4.0.1
* Change category of all analyzers to 'Roslynator'
* Migrate all options to EditorConfig
  * Enable/disable all analyzers
  * Enable/disable all refactorings
  * Enable/disable specific refactoring
  * Enable/disable all compiler diagnostics fixes
  * Enable/disable specific compiler diagnostic fix

* Add analyzer NormalizeWhitespaceAtBeginningOfFile (RCS0057)
* Add analyzer NormalizeWhitespaceAtEndOfFile (RCS0058)
* Add analyzer PlaceNewLineAfterOrBeforeNullConditionalOperator (RCS0059)
* Add analyzer UnnecessaryNullForgivingOperator (RCS1249)
* Add analyzer UseImplicitOrExplicitObjectCreation (RCS1250)
* Add refactoring ExpandPositionalRecord (RR0215)
* Add refactoring AddAllPropertiesToInitializer (RR0216)
* Add code fix for CS8403, CS8618 and CS8625

## 3.3.0 (2021-11-14)

* Bunch of bug fixes and small improvements
* Disable analyzers RCS1079 and RCS1090 by default

## 3.2.2 (2021-08-15)

* Ensure that shared assemblies with be loaded properly on .NET Core ([issue](https://github.com/JosefPihrt/Roslynator/issues/833))

## 3.2.1 (2021-06-30)

* Publish Roslynator for Visual Studio 2022 Preview
* Bug fixes and various improvements

## 3.2.0 (2021-04-26)

* Publish [Roslynator Testing Framework](https://www.nuget.org/packages/Roslynator.Testing.CSharp.Xunit)
* Support editorconfig to configure analyzer options ([commit](https://github.com/JosefPihrt/Roslynator/commit/da88ce64e0b3975ad69e05a1d4cdcc761f358a09))
* Update references to Roslyn API to 3.8.0
* A bunch of bug fixes

### Analyzers

* Add option to invert analyzer [RCS1016](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016) ([commit](https://github.com/JosefPihrt/Roslynator/commit/67a0fc5cfe9dd793cc6e504513ed6805678c1739))
* Add more cases to analyzer [RCS1218](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1218) ([commit](https://github.com/JosefPihrt/Roslynator/commit/37e8edb7a2eefdd4a7749dd6a3f5b473ebbdcc0a))
* Convert `!= null` to `is not null` ([RCS1248](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1248)) ([commit](https://github.com/JosefPihrt/Roslynator/commit/432a8fea3147447536dbb8fac47598ad1db68158))

### Code Fixes

* Add code fix for CS7036 ([commit](https://github.com/JosefPihrt/Roslynator/commit/9eae7307b9cab96c2d91e97aef8bda098c7e92d9))
* Add code fix for CS8632 ([commit](https://github.com/JosefPihrt/Roslynator/commit/2c1d9ca64d2305e1ce278e1db6563d82582c4613))
* Improve code fix for CS0029, CS0246 ([commit](https://github.com/JosefPihrt/Roslynator/commit/5557ad29412b5f758cb97da6e298e1f4b0d49e3d))
* Add option for code fix for CS1591 ([commit](https://github.com/JosefPihrt/Roslynator/commit/089dbed656556a526f236dce75eadffb4e1d78a0))

## 3.1.0 (2021-01-04)

* Add analyzer [RCS0056](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0056) (Line is too long)
* Add option to suppress diagnostic from Unity script methods (RCS1213)
* Consider syntax `var foo = Foo.Parse(value)` as having obvious type `Foo`
* Update references to Roslyn API to 3.7.0

## 3.0.1 (2020-10-19)

* Add analyzer [RCS0055](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0055) (Fix formatting of a binary expression chain)
* Add analyzer [RCS0054](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0054) (Fix formatting of a call chain)
* Add analyzer [RCS0053](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0053) (Fix formatting of a list)
* Add analyzer [RCS0052](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS0052) (Add newline before equals sign instead of after it (or vice versa))
* Add analyzer [RCS1248](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1248) (Use 'is null' pattern instead of comparison (or vice versa)) ([issue](https://github.com/JosefPihrt/Roslynator/issues/458))
* Add analyzer [RCS1247](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1247) (Fix documentation comment tag)
* Add analyzer option [RCS1207i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1207i) (Convert method group to anonymous function)
* Add analyzer option [RCS1090i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1090i) (Remove call to 'ConfigureAwait')
* Add analyzer option [RCS1018i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1018i) (Remove accessibility modifiers) ([issue](https://github.com/JosefPihrt/Roslynator/issues/260))
* Add analyzer option [RCS1014i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014i) (Use implicitly typed array)
* Add analyzer option [RCS1014a](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1014a) (Use implicitly typed array (when type is obvious))
* Add analyzer option [RCS1078i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1078i) (Use `string.Empty` instead of `""`)
* Add analyzer option [RCS1016a](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016a) (Convert expression-body to block body when expression is multi-line)
* Add analyzer option [RCS1016b](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1016b) (Convert expression-body to block body when declaration is multi-line)
* Disable by default analyzer [RCS1207i](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1207i) (Convert method group to anonymous function)
* Remove analyzer [RCS1219](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1219) (Call 'Enumerable.Skip' and 'Enumerable.Any' instead of 'Enumerable.Count')
* Rename analyzer "Avoid 'null' on left side of binary expression" to "Constant values should be placed on right side of comparisons" [RCS1098](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1098)
* Rename analyzer "Simplify boolean expression" to "Unnecessary null check" [RCS1199](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1199) ([issue](https://github.com/JosefPihrt/Roslynator/issues/373))

* More syntax is considered as having obvious type:
  * string literal
  * character literal
  * boolean literal
  * implicit array creation that contains only expressions whose type is obvious

## 3.0.0 (2020-06-16)

* Update references to Roslyn API to 3.5.0
* Introduce concept of "[Analyzer Options](https://github.com/JosefPihrt/Roslynator/blob/main/docs/AnalyzerOptions)"
* Reassign ID for some analyzers.
  * See "[How to: Migrate Analyzers to Version 3.0](https://github.com/JosefPihrt/Roslynator/blob/main/docs/HowToMigrateAnalyzersToVersion3)"
* Remove references to Roslynator assemblies from omnisharp.json on uninstall

## 2.9.0 (2020-03-13)

* Switch to Roslyn 3.x libraries
* Add `Directory.Build.props` file
* Add open configuration commands to Command Palette (VS Code) ([PR](https://github.com/JosefPihrt/Roslynator/pull/648))

### Bug Fixes

* Fix key duplication/handle camel case names in `omnisharp.json` ([PR](https://github.com/JosefPihrt/Roslynator/pull/645))
* Use prefix unary operator instead of postfix unary operator ([RCS1089](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1089)) ([issue](https://github.com/JosefPihrt/Roslynator/issues/639))
* Cast of `this` to its interface cannot be null ([RCS1202](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1202)) ([issue](https://github.com/JosefPihrt/Roslynator/issues/640))
* Do not remove braces in switch section if it contains 'using variable' ([RCS1031](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1031)) ([issue](https://github.com/JosefPihrt/Roslynator/issues/632))

### New Analyzers

* [RCS1242](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1242) (DoNotPassNonReadOnlyStructByReadOnlyReference).
* [RCS1243](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1243) (DuplicateWordInComment).
* [RCS1244](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1244) (SimplifyDefaultExpression).
* [RCS1245](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1245) (SimplifyConditionalExpression2) ([issue](https://github.com/JosefPihrt/Roslynator/issues/612)).

### Analyzers

* Disable analyzer [RCS1057](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1057) by default ([issue](https://github.com/JosefPihrt/Roslynator/issues/590)).
* Merge analyzer [RCS1156](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1156) with [RCS1113](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1113) ([issue](https://github.com/JosefPihrt/Roslynator/issues/650)).
  * `x == ""` should be replaced with `string.IsNullOrEmpty(x)`
* Improve analyzer [RCS1215](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1215) ([commit](https://github.com/JosefPihrt/Roslynator/commit/0fdd97f9a62463f8b004abeb17a8b8509374c35a)).
  * `x == double.NaN` should be replaced with `double.IsNaN(x)`
* Enable [RCS1169](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1169) and [RCS1170](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1170) if the type is read-only struct ([commit](https://github.com/JosefPihrt/Roslynator/commit/f34e105433dbc65686369adf712b0b99d93eaef7)).
* Improve analyzer [RCS1077](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1077) ([commit](https://github.com/JosefPihrt/Roslynator/commit/3ee275442cb16f6a9104b42d582ba7d76d6df88c)).
  * `x.OrderBy(y => y).Reverse()` can be simplified to `x.OrderByDescending(y => y)`
  * `x.SelectMany(y => y).Count()` can be simplified to `x.Sum(y => y.Count)` if `x` has `Count` or `Length` property
* Improve analyzer [RCS1161](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1161) - Declare explicit enum value using `<<` operator ([commit](https://github.com/JosefPihrt/Roslynator/commit/6b78496efe1a2f2678f2ef2a71986e2bee006863)).
* Improve analyzer [RCS1036](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1036) - remove empty line between documentation comment and declaration ([commit](https://github.com/JosefPihrt/Roslynator/commit/de0f1205671281679866e92edd9337a7416409e6)).
* Improve analyzer [RCS1037](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1037) - remove trailing white-space from documentation comment ([commit](https://github.com/JosefPihrt/Roslynator/commit/c3f7d193ee37d04de7e2c698aab7f3e1e6350e80)).
* Improve analyzer [RCS1143](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1143) ([commit](https://github.com/JosefPihrt/Roslynator/commit/4c4281ebdf8eb0aa1a77d5e5bfda71bc66cce1df))
  * `x?.M() ?? default(int?)` can be simplified to `x?.M()` if `x` is a nullable struct.
* Improve analyzer [RCS1206](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1206) ([commit](https://github.com/JosefPihrt/Roslynator/commit/88dd4cea4df07f036a8296511410ccff70f8fefe))
  * `(x != null) ? x.M() : default(int?)` can be simplified to `x?.M()` if `x` is a nullable struct.

## 2.3.0 (2019-12-28)

* Automatically update configuration in omnisharp.json (VS Code) ([PR](https://github.com/JosefPihrt/Roslynator/pull/623)).

## 2.2.0 (2019-09-28)

* Enable configuration for non-Windows systems (VS Code).

### Analyzers

* Disable analyzer [RCS1029](https://josefpihrt.github.io/docs/roslynator/analyzers/RCS1029) (FormatBinaryOperatorOnNextLine) by default.

## 2.1.4 (2019-08-13)

* Initial release of Roslynator for VS Code.
