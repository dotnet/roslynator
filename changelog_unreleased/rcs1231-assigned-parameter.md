### Fixed

- Fix analyzer RCS1231 to not report a parameter that is assigned only in some code paths (e.g. inside `if` or a loop) or passed by `ref`
