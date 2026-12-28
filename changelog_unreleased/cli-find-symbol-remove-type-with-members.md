### Fixed

- [CLI] Fix command `find-symbol --remove`
  - It no longer fails or removes unrelated code when both a type and its members are found
  - It no longer removes a type when only its primary constructor is found
  - It no longer removes a top-level statement
- [CLI] Fix command `find-symbol --unused` to not report class `Program` with top-level statements
