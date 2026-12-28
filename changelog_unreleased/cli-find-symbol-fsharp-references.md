### Fixed

- [CLI] Fix command `find-symbol --unused --remove` to not remove symbols that can be used in a project in an unsupported language (F#)
  - Command `find-symbol --unused` displays a warning if found symbols can be used in such project
