### Fixed

- [CLI] Fix command `generate-doc` with option `--files-layout flat-namespaces`
  - The command no longer fails if a type declares an operator.
  - Types that differ only in the number of type parameters (`C` and `C<T>`) no longer overwrite each other's files.
  - Explicit interface implementations no longer overwrite files of other members with the same name.
- [CLI] Fix command `generate-doc` to not use characters such as `<` in names of directories for explicitly implemented operators
