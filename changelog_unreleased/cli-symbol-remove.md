### Added

- [CLI] Add command `symbol remove` to remove declarations of symbols, for example `symbol remove --unused`
  - At least one of options `--unused`, `--symbol-kind`, `--visibility`, `--with-attribute` and `--without-attribute` is required.
  - Use option `--dry-run` to list symbols without changing files.
  - It replaces option `--remove` of command `symbol find`. The option is still supported but it is no longer listed in help.
