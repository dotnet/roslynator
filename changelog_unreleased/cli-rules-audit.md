### Added

- [CLI] Add command `rules audit` to find problems in the configuration of Roslynator analyzers
  - It finds rules that are disabled by default and have no configured severity, missing required options, invalid severities and option values, options of disabled rules, configured rules with no matching analyzer, duplicate keys and conflicting rules.
  - Use option `--fix` to fix issues. Missing required options and conflicting rules are fixed according to existing code. Rules are not configured or removed in a file that can be also used by a project that is not audited.
  - Use option `--fail-on-issues` to return a non-zero exit code, for example in CI. Rules that are not configured are not considered as issues.
