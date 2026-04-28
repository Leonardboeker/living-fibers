# Phase 1: Foundation + Conventions - Context

**Gathered:** 2026-04-28
**Status:** Ready for planning

<domain>
## Phase Boundary

Codify project conventions, C# style guards, machine setup documentation, and sync hygiene before any geometry code is written. Pure infrastructure phase: no user-facing behavior, no Rhino/GH geometry, no runtime logic.

</domain>

<decisions>
## Implementation Decisions

### Claude's Discretion

All implementation choices are at Claude's discretion — pure infrastructure phase. Defaults from PROJECT.md and research apply:
- Rhino 8 pin documented in MACHINE_SETUP.md
- C# style guide written as referenceable doc (ASCII, `ref object`, no `out var`, no pattern matching) — sourced from `55_C#_GH_Editor/CLAUDE.md` conventions
- Lint script: bash-grep based, flags violations of style rules
- `.gh`-size pre-commit check: bash hook with configurable threshold (default 5 MB warns)
- Directory structure created: `templates/`, `projects/living-fibers/`, `demo/`
- Storage convention for scripts: parallel save into `templates/` AND `projects/living-fibers/` documented in CONTRIBUTING.md or repo README

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets

- `55_C#_GH_Editor/CLAUDE.md` — source of style-guide conventions
- `55_C#_GH_Editor/grasshopper_csharp_learnings.md` — 2300+ lines of API rules; reference, do not copy
- `55_C#_GH_Editor/projects/unroll-surfaces/*.cs` — existing scripts that will be wrapped as adapters in later phases (no Phase 1 dependency)

### Established Patterns

- Convention from `55_C#_GH_Editor`: parallel storage in `templates/` + `projects/<name>/`
- File-name versioning: `_V1`, `_V2` suffix
- ASCII-only source; `ref object` for C# Script Component outputs

### Integration Points

- Repo root: `D:\Projekte\SynologyDrive\58_Living_Fibers_GH_Plugin`
- `.gitignore` already covers Rhino/GH binaries, build artifacts, Synology sync folders
- Git pre-commit hooks: `.git/hooks/pre-commit` (bash on Git for Windows)

</code_context>

<specifics>
## Specific Ideas

- C# style guide must be a single referenceable file (e.g., `docs/STYLE.md` or `CONTRIBUTING.md`) — referenced by CLAUDE.md
- Lint script grep-checks: `out var`, `=> ` (lambda short form arrow in body — careful with false positives), `is ` pattern matching, switch expressions, non-ASCII bytes
- `.gh`-size hook: warn (not block) above threshold; let user override
- MACHINE_SETUP.md targets: working Rhino 8.20+, GH installed, `55_C#_GH_Editor/projects/unroll-surfaces/` available locally for script reuse, junction notes for Synology multi-machine setups

</specifics>

<deferred>
## Deferred Ideas

- Compiled `.gha` build pipeline (Phase 8 / v2)
- CI/CD (out of scope, single-developer repo)
- Yak distribution manifest (v2)

</deferred>
