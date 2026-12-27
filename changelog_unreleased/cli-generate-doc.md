### Fixed

- [CLI] Fix command `generate-doc` to not delete the generated root file
- [CLI] Fix command `generate-doc` to not delete the output directory if it is the current directory (or its parent directory) or if it contains the solution or any of its projects
- [CLI] Fix command `generate-doc` to not generate documentation of types excluded with `--include` or `--exclude`
- [CLI] Fix command `generate-doc` to not list excluded types on a namespace page and members from excluded files on a type page
