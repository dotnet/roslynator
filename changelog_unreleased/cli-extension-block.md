### Fixed

- [CLI] Fix commands `find-symbol`, `list-symbols` and `generate-doc` to not fail when the code contains an extension block (C# 14)
  - Command `generate-doc` does not list members of an extension block yet.
