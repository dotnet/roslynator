### Fixed

- [CLI] Fix commands `find-symbol`, `list-symbols` and `generate-doc` to not fail when the code contains an extension block (C# 14)
  - Commands `list-symbols` and `generate-doc` do not list members of an extension block yet.
