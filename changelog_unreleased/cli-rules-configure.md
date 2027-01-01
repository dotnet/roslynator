### Added

- [CLI] Add command `rules configure` to enable Roslynator analyzers that are disabled by default according to existing code
  - It adds rules that existing code already complies with to `.editorconfig`, together with values of their options. Rules that are already configured are not changed.
  - Use option `--config-file` to specify which `.editorconfig` should be changed if there are more of them.
  - Use option `--max-diagnostics` to also enable rules that report a limited number of diagnostics in existing code. The limit applies to each rule separately. Default is 0.
  - Use option `--mode all` to enable all rules that can be enabled.
  - Use option `--severity` to change severity of enabled rules. Default is `suggestion`.
  - Use option `--dry-run` to show the result without changing any file.
