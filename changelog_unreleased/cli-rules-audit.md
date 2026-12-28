### Added

- [CLI] Add command `rules audit` to find problems in the configuration of Roslynator analyzers
  - It finds rules that are disabled by default and have no configured severity, missing required options, invalid option values, options of disabled rules, configured rules with no matching analyzer, duplicate keys and conflicting rules.
  - Use option `--fix` to fix issues that can be fixed without analyzing source code.
  - Use option `--fail-on-issues` to return a non-zero exit code, for example in CI. Rules without configured severity are not considered as issues.
