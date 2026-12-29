### Removed

- [CLI] Remove obsolete command `migrate`
  - The command only migrated configuration to version 3.0 of the analyzers.
- [CLI] Remove obsolete option `--end-of-line` (command `format`)
  - The option had no effect.

### Changed

- [CLI] Hide option `--culture` of command `format` from help
  - The option has no effect. It is still accepted.

### Fixed

- [CLI] Fix command `generate-doc` to not ignore option `--include-system-namespace`
