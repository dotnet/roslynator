### Fixed

- [CLI] Fix help text of `--ignore-compiler-diagnostics` (command `analyze`) and `--file-banner` (command `fix`)
- [CLI] Fix supported .NET SDK versions in the NuGet readme
- [CLI] Fix examples in the documentation of command `rename-symbol`
  - Use `--new-name-from` and `--match-from` when the value is a path to a file.
  - Fix quoting in the example with lambda parameters so it works in bash and zsh.
