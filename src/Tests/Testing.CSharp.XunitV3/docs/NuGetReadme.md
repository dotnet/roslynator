# Roslynator.Testing.CSharp.XunitV3

Testing framework for unit-testing [Roslyn](https://github.com/dotnet/roslyn) analyzers, refactorings, and code fixes with [xunit.v3](https://xunit.net/docs/getting-started/v3/whats-new).

This package has the same API as [Roslynator.Testing.CSharp.Xunit](https://www.nuget.org/packages/Roslynator.Testing.CSharp.Xunit) (namespace `Roslynator.Testing.CSharp.Xunit`, classes `XunitDiagnosticVerifier`, `XunitRefactoringVerifier` and `XunitCompilerDiagnosticFixVerifier`), but it depends on `xunit.v3.assert` instead of the xunit v2 `xunit.assert`. To move a test project from xunit v2 to xunit.v3, replace the package reference:

```xml
<PackageReference Include="Roslynator.Testing.CSharp.XunitV3" Version="..." />
```

## Choosing the Roslyn version

This package depends on `Microsoft.CodeAnalysis.*` with a low minimum version, so it does not force a particular Roslyn version on your test project. Add a reference to the Roslyn version you want your tests to run against - typically the same version your analyzer library is built for:

```xml
<PackageReference Include="Microsoft.CodeAnalysis.CSharp.Workspaces" Version="4.14.0" />
```

The chosen version raises the maximum C# language version the parser can accept (for example, Roslyn 3.8 supports up to C# 9). Test sources still parse at `CSharpParseOptions.Default` (not `Latest`) unless you set parse options / `LanguageVersion` (for example via `WithParseOptions` and `LanguageVersion.Latest`).

## Usage

Examples in the Roslynator repository:

* Analyzer tests: [Analyzers.Tests](https://github.com/dotnet/roslynator/tree/main/src/Tests/Analyzers.Tests), [CodeAnalysis.Analyzers.Tests](https://github.com/dotnet/roslynator/tree/main/src/Tests/CodeAnalysis.Analyzers.Tests), and [Formatting.Analyzers.Tests](https://github.com/dotnet/roslynator/tree/main/src/Tests/Formatting.Analyzers.Tests)
* Refactoring tests: [Refactorings.Tests](https://github.com/dotnet/roslynator/tree/main/src/Tests/Refactorings.Tests)
* Compiler diagnostic fix tests: [CodeFixes.Tests](https://github.com/dotnet/roslynator/tree/main/src/Tests/CodeFixes.Tests)

## Feedback

* File an issue on [GitHub](https://github.com/dotnet/roslynator/issues/new)
* Follow on [Twitter](https://twitter.com/roslynator)

## Related Products

* [Roslynator 2026 (VS 2022 17.14+ / VS 2026)](https://marketplace.visualstudio.com/items?itemName=josefpihrt.Roslynator2026)
* [Roslynator for Visual Studio 2022](https://marketplace.visualstudio.com/items?itemName=josefpihrt.Roslynator2022)
* [Roslynator for VS Code](https://marketplace.visualstudio.com/items?itemName=josefpihrt-vscode.roslynator)
* [Roslynator Command-line Tool](https://www.nuget.org/packages/Roslynator.DotNet.Cli)
