## Overview

* A collection of refactorings and compiler diagnostic fixes for C#, powered by [Roslyn](https://github.com/dotnet/roslyn).
* [Project website](https://github.com/dotnet/roslynator)
* [List of refactorings](https://josefpihrt.github.io/docs/roslynator/refactorings)
* [List of code fixes for CS diagnostics](https://josefpihrt.github.io/docs/roslynator/fixes)
* [Release notes](https://github.com/dotnet/roslynator/blob/main/CHANGELOG.md)

Analyzers are not included in this extension. Use NuGet packages [Roslynator.Analyzers](https://www.nuget.org/packages/roslynator.analyzers) and [Roslynator.Formatting.Analyzers](https://www.nuget.org/packages/roslynator.formatting.analyzers) to enable analyzers in Visual Studio and `dotnet build`.

The 4.x extension (Roslynator 2022) bundled both packages, so you need to reference both of them to get the same analyzers after migrating. Most formatting analyzers are disabled by default and have to be enabled in `.editorconfig`.

## Donation

Although Roslynator is free of charge, [donations](https://www.paypal.com/cgi-bin/webscr?cmd=_s-xclick&hosted_button_id=BX85UA346VTN6) are welcome and support further development.

## Related Products

* Package [Roslynator.Analyzers](http://www.nuget.org/packages/Roslynator.Analyzers/) contains analyzers.
* Package [Roslynator.Formatting.Analyzers](http://www.nuget.org/packages/Roslynator.Formatting.Analyzers/) contains formatting analyzers.
* [Roslynator for Visual Studio 2022](https://marketplace.visualstudio.com/items?itemName=josefpihrt.Roslynator2022) (last 4.x release)

## Documentation

* [How to Configure Roslynator](https://josefpihrt.github.io/docs/roslynator/configuration)
* [Analyzers vs. Refactorings](https://josefpihrt.github.io/docs/roslynator/analyzers-vs-refactorings)
