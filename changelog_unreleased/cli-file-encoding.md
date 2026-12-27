### Fixed

- [CLI] Fix commands `fix`, `format`, `rename-symbol`, `spellcheck` and `find-symbol --remove` to not corrupt a file whose encoding is different from the expected one (e.g. `windows-1250` instead of UTF-8)
  - Such a file is skipped and a warning is written. Its encoding can be specified with `-p CodePage=<CODE_PAGE>`.
