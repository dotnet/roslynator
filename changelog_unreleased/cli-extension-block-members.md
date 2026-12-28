### Added

- [CLI] Add members of extension blocks (C# 14) to the output of commands `list-symbols` and `generate-doc`

### Fixed

- [CLI] Fix command `list-symbols` with option `--external-assemblies` to not list methods that the compiler generates for members of extension blocks
- [CLI] Fix command `list-symbols` to not fail when a method returns a tuple and its parameter has an attribute
- [CLI] Fix command `list-symbols` with option `--wrap-list parameters` to not wrap a tuple in the return type
