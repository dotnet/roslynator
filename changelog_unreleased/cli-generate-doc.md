### Breaking

- [CLI] Command `generate-doc` no longer deletes the output directory
  - The command fails if the output directory is not empty.
  - Delete the content of the directory before running the command or use option `--no-delete` to keep existing files.

### Fixed

- [CLI] Fix command `generate-doc` to not delete the generated root file
- [CLI] Fix command `generate-doc` to not generate documentation of types excluded with `--include` or `--exclude`
- [CLI] Fix command `generate-doc` to not list excluded types, namespaces that contain only excluded types and members from excluded files
