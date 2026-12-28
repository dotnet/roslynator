### Fixed

- [CLI] Fix GitLab and SARIF reports of command `analyze` to contain the message of a diagnostic instead of the title of a rule
  - Compiler errors had an empty text because they do not have a title.
