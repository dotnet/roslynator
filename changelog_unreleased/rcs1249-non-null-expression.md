### Fixed

- Fix analyzer RCS1249 to also report null-forgiving operator on an expression that is known to be not null, e.g. `typeof(C).Assembly!`
- Fix analyzer RCS1249 to not report an argument that may be null if the return value is annotated with `[return: NotNullIfNotNull]`, e.g. `Path.GetFileName(path!).Length`
