### Fixed

- [CLI] Display only a message instead of a stack trace when an error is caused by invalid input, such as a path that does not exist
  - The stack trace is still displayed with `--verbosity diagnostic`.
- [CLI] Create missing directory for a file specified with option `--output` (commands `analyze` and `list-symbols`)
