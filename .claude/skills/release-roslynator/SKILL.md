---
name: release-roslynator
description: Use when shipping a roslynator release, assembling changelog_unreleased into CHANGELOG.md, updating the VS Code extension changelog, creating a GitHub v* release, or optionally tagging cli-v*.
---

# Release Roslynator

## Overview

Four hard-gated steps: changelog PR → merge → GitHub release (`v*`) → optional CLI tag (`cli-v*`). Versions come from the user. GitVersion derives package versions from tags — do not hardcode in props.

**Violating the letter of the gates is violating the spirit of the gates.** Do not batch steps or confirm once for the whole release.

## Prerequisites

- **Analyzer/extension version** (e.g. `4.17.0`) — required. If missing: **STOP. Do NOT proceed.** Ask the user.
- **CLI version** (e.g. `0.15.0` / `cli-v0.15.0`) — only needed if Step 4 is confirmed.

**Not for:** day-to-day contributor work.

## Hard gates

Before each step below: present what you will do, then use interactive confirmation (`AskQuestion` if available; otherwise ask and wait). Do **not** use markdown checkboxes.

**STOP. Do NOT proceed** to the next step until the user explicitly confirms the current step. Providing a CLI version does **not** skip Step 4 confirmation.

## Quick Reference

| Step | Gate | Action |
|------|------|--------|
| 1 | Confirm before push/PR | Changelog PR (`changelog_unreleased/` → root `CHANGELOG.md` + VS Code `package/CHANGELOG.md`) |
| 2 | Confirm before merge | Check for late entries; squash-merge PR; pull `main` |
| 3 | Confirm before create | Check for leftover entries; GitHub release → creates `vX.Y.Z`; title same as tag (`vX.Y.Z`) |
| 4 | Opt-in only | Optional `cli-v*` tag on a real commit; push |

CI / GitVersion details: [references/release-and-ci.md](references/release-and-ci.md).

## Step 1 — Changelog PR

**STOP until user confirms Step 1.**

1. Branch from latest `main` (e.g. `release/X.Y.Z`; use another name such as `release/X.Y.Z-2` when repeating this step).
2. Preview the new section. The script needs `gh` signed in and the .NET 10 SDK or newer:

   ```bash
   dotnet run .claude/skills/release-roslynator/scripts/release_changelog.cs -- --version X.Y.Z --dry-run
   ```

   If it reports errors, fix the named files in `changelog_unreleased/` and run it again. Do not assemble the section by hand.
3. Run it without `--dry-run`. It:
   - merges the files in [`changelog_unreleased/`](../../../changelog_unreleased/README.md) and anything left under `## [Unreleased]` into `## [X.Y.Z] - YYYY-MM-DD`
   - adds PR links, authors (except the maintainer and bots) and `RCS` / `RR` docs links
   - writes the section to root [`CHANGELOG.md`](../../../CHANGELOG.md) and [`src/VisualStudioCode/package/CHANGELOG.md`](../../../src/VisualStudioCode/package/CHANGELOG.md)
   - deletes the used files
4. Review the wording and order of the entries. Make any edit in root `CHANGELOG.md` only, then run the script again: it copies the section to the VS Code changelog. Show the final section to the user before pushing.
5. Commit, push, open PR — title `Bump version to X.Y.Z`.

**STOP.** Wait for Step 2 confirmation.

## Step 2 — Merge

**STOP until user confirms Step 2.**

Check that no entry was merged to `main` in the meantime:

```bash
git fetch origin main
git diff --stat HEAD...origin/main -- :/changelog_unreleased :/CHANGELOG.md
```

If it prints anything, merge `origin/main` into the release branch, run the script again with the same version (it adds the new entries to the existing section), push, and repeat Step 2.

If the merge reports a modify/delete conflict, an entry that is already in the version section was edited on `main`. Keep the file, remove the old text of the entry from the version section in root `CHANGELOG.md`, complete the merge and then run the script.

If it reports a conflict in `CHANGELOG.md`, an entry was added there directly. Keep both sides, with the new entry under the right heading of the version section, complete the merge and then run the script.

Squash-merge the bump PR (after CI is acceptable to the user):

```bash
gh pr merge <PR_NUMBER> --squash
```

Pull latest `main`. Note the squash commit SHA on `main`.

**STOP.** Wait for Step 3 confirmation.

## Step 3 — GitHub release

**STOP until user confirms Step 3.**

Check the commit that will be tagged. It must list only `changelog_unreleased/README.md`, and `## [Unreleased]` in its `CHANGELOG.md` must be empty:

```bash
git ls-tree --full-tree --name-only <sha> changelog_unreleased/
```

Otherwise the release would contain a change that is missing from its changelog. If the entry was merged after the bump PR, use the squash commit of the bump PR as the target. If it is already in the bump commit, **STOP** and repeat Step 1 with the same version.

Create the analyzer/extension release (this creates/pushes tag `vX.Y.Z` and triggers publish CI):

- Tag: `vX.Y.Z`
- Title: `vX.Y.Z` (same as tag, **with** `v` prefix)
- Notes: body of `## [X.Y.Z]` from root `CHANGELOG.md` (sections under that header, not the heading line alone)
- Target: the checked squash commit on `main`

Example:

```bash
gh release create "vX.Y.Z" --title "vX.Y.Z" --notes "..." --target "<sha>"
```

**STOP.** Wait for Step 4 confirmation (or user declines CLI tagging).

## Step 4 — Optional CLI tag

**STOP until user opts in.** If they decline, the release workflow ends here.

If yes (CLI version required — ask if missing):

1. `git checkout main && git pull origin main`
2. Tag `cli-vA.B.C` on a real commit (same commit as `vX.Y.Z` unless the user specifies otherwise)
3. `git push origin cli-vA.B.C`
4. Verify both `v*` and `cli-v*` resolve to commits (`git rev-parse`, `git ls-remote`)

Do not amend published tags.

## Common Mistakes

| Mistake | Fix |
|---------|------|
| Title `4.17.0` without `v` | Title matches tag: `v4.17.0` |
| Tag CLI because version was in the prompt | Step 4 is opt-in; still ask |
| Write the version section by hand | Run `release_changelog.cs` |
| Tag a commit with files left in `changelog_unreleased/` | Check the target commit in Step 3 |
| Merge + release + CLI in one go | Four separate STOPs |
| Soft “ask later” while editing/pushing | Confirm **before** push/PR, merge, `gh release create`, CLI tag push |
| Same tag for CLI and analyzers | `v*` vs `cli-v*` |
| Amend published tag | New tag instead |
| Hardcode version in props | GitVersion + tags |
