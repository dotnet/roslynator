### Changed

- [CLI] Command `analyze` with option `--output` writes an empty report when no diagnostics are found, in all formats (`xml`, `gitlab`, `sarif`)
  - Previously, no file was written and an existing file kept the diagnostics from an earlier run.
  - The file is still not written when a project or solution fails to load and no diagnostics are found.
