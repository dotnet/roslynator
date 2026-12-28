### Fixed

- [CLI] Fix commands `analyze`, `format`, `generate-doc`, `list-symbols`, `lloc`, `loc` and `rename-symbol` to skip projects in an unsupported language (F#) instead of failing with an exception
- Fix `SymbolRenamer.RenameSymbolsAsync` to skip projects in an unsupported language (F#) when renaming symbols in a solution or a list of projects
