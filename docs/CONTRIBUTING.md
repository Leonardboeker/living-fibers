# Contributing (Living Fibers GH Plugin)

How to add code to this repo without breaking conventions or the Synology sync.
Pure ASCII. Read after `docs/MACHINE_SETUP.md` and BEFORE writing C#.

## 1. Parallel-Save Rule (FOUND-02)

**Rule (one line):** Every `.cs` lives in `templates/<name>_V<n>.cs` AND `projects/living-fibers/<name>_V<n>.cs`.

Every C# script in this repo is saved in **both** locations:

- `templates/<name>_V<n>.cs` - the generic, reusable copy intended for cross-project use
- `projects/living-fibers/<name>_V<n>.cs` - the project-specific copy that may diverge

When you create or modify a script, save it to both paths. When `templates/foo_V1.cs` and
`projects/living-fibers/foo_V1.cs` diverge intentionally (project-specific tweak), document the
divergence at the top of the project copy in a `// PROJECT-SPECIFIC: ...` comment block.

This convention is inherited from `D:/Projekte/SynologyDrive/55_C#_GH_Editor/CLAUDE.md`. It exists
so that scripts written for Living Fibers stay reusable in future studio projects (templates/)
while still allowing project-only adjustments without polluting the generic copy.

## 2. Versioning

- Filename suffix: `_V1`, `_V2`, ...
- **Never** overwrite an existing version.
- **Never** rename a versioned file.
- Old versions stay in place. Bumping a version means a new file, not an in-place edit.

If a script becomes obsolete, leave the old `_V<n>.cs` files where they are. Discoverability
beats tidy folders here.

## 3. Style

Read `docs/STYLE.md` BEFORE writing any C#. Hard rules in summary: ASCII only, `ref object`
outputs, no `out var`, no pattern matching, no modern C# features. The pre-commit lint
(Plan 01-02) enforces these mechanically.

## 4. Demo Files vs Pipeline Files

- `demo/*.gh` - demonstration files. May internalize geometry up to roughly 500 KB to be
  self-contained for new collaborators. Tag with a clearly named `Internalised:` group on
  the canvas.
- Main pipeline `.gh` files (anywhere outside `demo/`): **never** internalize geometry above
  500 KB. Reason: Pitfall #8 - internalized data bloats `.gh` files, which then thrash
  Synology sync, generate conflict copies, and balloon the repo size.

The pre-commit hook (Plan 01-02) warns when any `.gh` file exceeds 5 MB. Treat that warning
as a strong "stop and check what got internalized" signal, not a rubber stamp.

## 5. Asset Placement

Plugin-functional assets - icons used by the eventual `.gha`, manifest fragments, anything
referenced by relative path from a `.cs` or `.gh` file - go in `assets/` at repo root.
**Never** under `09_Medien` (Pitfall #9 - the junction breaks on every collaborator clone).

Renders, fabrication photos, and videos go in `09_Medien/` - those are not build inputs.

## 6. Commit Hygiene

Before each commit:

1. Run `scripts/lint-csharp.sh` (Plan 01-02) on changed `.cs` files - or just let the
   pre-commit hook run it for you.
2. Verify any modified `.gh` files are under 5 MB (`ls -lh path/to/file.gh`).
3. Confirm no `.3dm`, `.3dmbak`, `bin/`, `obj/`, or `.gha` files are staged - the root
   `.gitignore` excludes them, but a `git add -A` from a sub-directory can still slip them in.
4. Commit message scope: tag with `(<phase>-<plan>)` - e.g., `feat(02-01): add fin-loft
   sanity check`. Keeps the GSD execution trail readable.

When in doubt about whether a file belongs in git: ask in `00_Admin/` notes or open an issue;
do not commit it speculatively.

<!-- generated 2026-04-28 -->
