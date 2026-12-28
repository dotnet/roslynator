### Added

- [CLI] Add command `rules configure` to enable Roslynator analyzers that are disabled by default according to existing code
  - It adds rules that existing code already complies with to `.editorconfig`, together with values of their options. Rules that are already configured are not changed.
  - Use option `--mode all` to enable all rules that can be enabled.
  - Use option `--severity` to change severity of enabled rules. Default is `suggestion`.
  - Use option `--dry-run` to show the result without changing any file.
  - No file is changed if `.editorconfig` is also used by projects or source files that are not analyzed.
