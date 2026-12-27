# Unreleased changes

Each pull request with a user-facing change adds its own file to this folder instead of editing `CHANGELOG.md`, so pull requests do not conflict with each other. The files are assembled into `CHANGELOG.md` and deleted when a new version is released.

## Add an entry

Create a Markdown file in this folder. The name does not matter as long as it is unique, so make it descriptive, for example `rcs1134-labeled-continue.md`:

```markdown
### Fixed

- Fix analyzer RCS1134 to not report `continue` with a label (C# 15)
```

- Allowed headings: `### Added`, `### Breaking`, `### Changed`, `### Deprecated`, `### Removed`, `### Fixed`, `### Security`. A file can contain more than one.
- Each entry starts with `- `. Indent its nested bullets and continuation lines by two spaces.
- Start the entry with `[CLI]` or `[Testing Framework]` if the change belongs there.
- Describe the change for users, not the implementation.
- Do not rename a file of another pull request or add entries to it. The pull request is found by the commit that added the file.

These are added automatically during the release, so leave them out:

- the link to the pull request and its author
- links to the documentation of `RCS####` and `RR####` (write the ids without backticks, otherwise they are not linked)

If the entry belongs to a different pull request than the one that adds the file, end it with `([PR](https://github.com/dotnet/roslynator/pull/1234))`. That link is then used instead.

Changes that do not affect users (CI, refactoring, tests, internal docs) need no entry.

## Check the format

CI checks the format. To check it locally, run this from the root of the repository (requires the .NET 10 SDK or newer):

```bash
dotnet run .claude/skills/release-roslynator/scripts/release_changelog.cs -- --check
```
