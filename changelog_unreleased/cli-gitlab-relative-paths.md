### Fixed

- [CLI] Fix GitLab report of command `analyze` to contain relative paths even if no file filter is used
  - If multiple projects or solutions are analyzed, paths are relative to their common directory.
