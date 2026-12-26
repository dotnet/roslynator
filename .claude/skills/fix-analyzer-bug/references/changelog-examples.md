# Changelog Examples

Add a new file to `changelog_unreleased/`, for example `changelog_unreleased/rcs1046-async-void.md`. Format: [changelog_unreleased/README.md](../../../../changelog_unreleased/README.md).

## Analyzer fix

```markdown
### Fixed

- Fix analyzer RCS1046 to report `async void` methods without `Async` suffix
```

## Refactoring fix

Use `RR####` instead of `RCS####`.

## Compiler diagnostic fix

```markdown
### Fixed

- Fix code fix for CS0165 to initialize unassigned locals correctly
```

## CLI fix

Prefix with `[CLI]`.

## Patterns

- Plain-language behavior change
- Backticks for code identifiers, but not for `RCS####` / `RR####` ids: they become docs links during the release
- No PR, author or issue link: the PR link and author are added during the release
