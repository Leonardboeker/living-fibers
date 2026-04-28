---
phase: 01-foundation-conventions
verified: 2026-04-28T15:00:00Z
status: passed
score: 9/9 must-haves verified
re_verification: false
gaps: []
human_verification:
  - test: "Clone repo on collaborator machine, run MACHINE_SETUP.md steps 1-6"
    expected: "Rhino 8.20+ opens, Grasshopper Roslyn editor is visible, C# A=(object)123 resolves"
    why_human: "Requires a physical Rhino installation; cannot verify without running the GUI"
---

# Phase 01: Foundation Conventions Verification Report

**Phase Goal:** Project conventions, style guards, and machine setup are codified before any geometry code is written.
**Verified:** 2026-04-28
**Status:** PASSED
**Re-verification:** No - initial verification

---

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|---------|
| 1 | Repo has top-level directories templates/, projects/living-fibers/, demo/, assets/ | VERIFIED | All directories present (`ls` confirmed) |
| 2 | docs/STYLE.md documents ASCII-only, ref object, no out var, no pattern matching | VERIFIED | File 86 lines; grep: ASCII=5, ref object=4, out var=3, pattern matching=2 |
| 3 | docs/MACHINE_SETUP.md documents Rhino 8.20 pin and 09_Medien junction recovery | VERIFIED | grep: Rhino 8.20=2, mklink=3, 09_Medien=9 |
| 4 | docs/CONTRIBUTING.md documents parallel-save rule (templates/ AND projects/living-fibers/) | VERIFIED | grep -cE matches=1 on the one-line rule summary |
| 5 | README.md links all three docs and shows directory map | VERIFIED | Each link grepped >=1; Plugin development section present |
| 6 | Pre-commit hook blocks commits with C# style violations | VERIFIED | lint-csharp.sh exits 1 on lint-bad.cs; pre-commit invokes it; hook exits 0 on clean tree |
| 7 | Pre-commit hook warns (does not block) when .gh files exceed 5 MB | VERIFIED | check-gh-size.sh always exits 0; test-gh-size.sh all tests passed |
| 8 | Developer installs hook with one command: bash scripts/install-hooks.sh | VERIFIED | Installer exits 0; core.hooksPath=.githooks confirmed |
| 9 | Both lint and size-check self-tests pass | VERIFIED | test-lint.sh: all tests passed; test-gh-size.sh: all tests passed |

**Score:** 9/9 truths verified

---

### Required Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `templates/.gitkeep` | Top-level scripts dir exists | VERIFIED | Present |
| `projects/living-fibers/.gitkeep` | Project-specific scripts dir exists | VERIFIED | Present |
| `demo/.gitkeep` | Demo .gh files dir exists | VERIFIED | Present |
| `assets/.gitkeep` | Plugin-functional assets dir exists | VERIFIED | Present |
| `docs/STYLE.md` | C# style guide - contains "ASCII" | VERIFIED | 86 lines, pure ASCII, contains all required terms |
| `docs/MACHINE_SETUP.md` | Rhino version pin + path setup - contains "Rhino 8.20" | VERIFIED | 88 lines, contains mklink + 09_Medien |
| `docs/CONTRIBUTING.md` | Parallel-save rule - contains "templates/" | VERIFIED | 74 lines, one-line rule summary regex-matched |
| `README.md` | Repo entry point - contains "docs/STYLE.md" | VERIFIED | All three doc links present |
| `scripts/lint-csharp.sh` | C# style linter, exits non-zero on violations | VERIFIED | 77 lines, executable, exits 1 on lint-bad.cs |
| `scripts/check-gh-size.sh` | .gh size check, warn-only | VERIFIED | 36 lines, executable, always exits 0 |
| `scripts/install-hooks.sh` | One-shot hook installer | VERIFIED | 23 lines, executable, sets core.hooksPath |
| `.githooks/pre-commit` | Git pre-commit hook delegating to both scripts | VERIFIED | 39 lines, executable, references both scripts |
| `scripts/test-fixtures/lint-good.cs` | Clean C# fixture | VERIFIED | Present |
| `scripts/test-fixtures/lint-bad.cs` | Intentionally violating fixture with non-ASCII byte | VERIFIED | Present; all 7 lint categories fire |

---

### Key Link Verification

| From | To | Via | Status | Details |
|------|----|-----|--------|---------|
| `README.md` | `docs/STYLE.md` | markdown link | WIRED | grep match confirmed |
| `README.md` | `docs/MACHINE_SETUP.md` | markdown link | WIRED | grep match confirmed |
| `README.md` | `docs/CONTRIBUTING.md` | markdown link | WIRED | grep match confirmed |
| `docs/CONTRIBUTING.md` | `templates/` + `projects/living-fibers/` | parallel-save rule | WIRED | single-line rule matches regex `templates/.*projects/living-fibers/` |
| `docs/MACHINE_SETUP.md` | `09_Medien` junction recovery | documented mklink /J | WIRED | 3 matches for "mklink" |
| `.githooks/pre-commit` | `scripts/lint-csharp.sh` | shell invocation | WIRED | 2 grep matches; hook exits 0 on clean tree |
| `.githooks/pre-commit` | `scripts/check-gh-size.sh` | shell invocation | WIRED | 1 grep match; invoked when .gh files staged |
| `scripts/install-hooks.sh` | `.githooks/` | git config core.hooksPath | WIRED | core.hooksPath=.githooks confirmed after install |

---

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|------------|-------------|--------|---------|
| FOUND-01 | 01-01 | Style guide as referenceable file (ASCII-only, ref object, no out var, no pattern matching) | SATISFIED | docs/STYLE.md exists; all four rule terms grepped >=1 |
| FOUND-02 | 01-01 | Directory structure (templates/, projects/living-fibers/, demo/); parallel-save rule documented | SATISFIED | All dirs exist; CONTRIBUTING.md one-line rule present |
| FOUND-03 | 01-01 | MACHINE_SETUP.md pins Rhino 8.20+ and documents 09_Medien junction recovery | SATISFIED | Rhino 8.20 grepped=2, mklink grepped=3 |
| FOUND-04 | 01-02 | Pre-commit check warns on .gh files above 5 MB (never blocks) | SATISFIED | check-gh-size.sh exits 0; WARN printed above threshold; test passes |
| FOUND-05 | 01-02 | Lint script checks C# style rules (ASCII, no modern features) before commit | SATISFIED | lint-csharp.sh exits 1 on violations; all 7 categories fire; test passes |

No orphaned requirements: all five FOUND-0x requirements mapped to plans and verified implemented.

---

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
|------|------|---------|----------|--------|
| (none) | - | - | - | - |

Scan covered: docs/STYLE.md, docs/MACHINE_SETUP.md, docs/CONTRIBUTING.md, README.md, scripts/lint-csharp.sh, scripts/check-gh-size.sh, scripts/install-hooks.sh, .githooks/pre-commit. No TODO/FIXME, no empty implementations, no placeholder returns. All scripts contain real logic (grep-based checks, POSIX control flow, actual git config mutation). docs are substantive (74-88 lines each).

Notable design decision (not an anti-pattern): the pre-commit hook restricts the lint scope to `templates/` and `projects/living-fibers/` only, explicitly excluding `scripts/test-fixtures/` which intentionally violates STYLE.md. This is correct and documented in the hook header.

---

### Human Verification Required

#### 1. Collaborator machine setup walkthrough

**Test:** On a fresh machine with Rhino 8.20+ installed, follow docs/MACHINE_SETUP.md sections 1-6 sequentially.
**Expected:** After running `bash scripts/install-hooks.sh`, dropping a C# Script component in Grasshopper opens the Roslyn editor (multi-pane with IntelliSense), and pasting `A = (object)123;` resolves correctly.
**Why human:** Requires a physical Rhino GUI installation with a non-Leo machine; cannot be verified programmatically.

---

### Commits Verified

All commits documented in SUMMARYs confirmed present in git log:

| Commit | Plan | Task |
|--------|------|------|
| 8217fe5 | 01-01 | Directory scaffold |
| 2dbdb34 | 01-01 | docs/STYLE.md |
| 5a54531 | 01-01 | docs/MACHINE_SETUP.md + docs/CONTRIBUTING.md |
| e840e15 | 01-01 | README.md plugin section |
| 3f8a55e | 01-02 | lint script + fixtures + self-test |
| dda0997 | 01-02 | .gh size check + self-test |
| 7aa839f | 01-02 | pre-commit hook + installer + .gitignore |

---

## Summary

Phase 01 goal is fully achieved. All five FOUND requirements (FOUND-01 through FOUND-05) are satisfied by concrete, substantive, wired artifacts:

- Convention docs (STYLE, MACHINE_SETUP, CONTRIBUTING) are 74-88 lines each, pure ASCII, and linked from README.md - they are referenceable references, not stubs.
- The lint script (lint-csharp.sh) detects all seven forbidden categories and is confirmed by a self-test that checks each category individually.
- The size check (check-gh-size.sh) is correctly warn-only (always exits 0) with a configurable threshold.
- The pre-commit hook correctly scopes lint to production directories only, preserving the ability to commit test fixtures.
- Both self-tests pass in the actual environment (Git for Windows bash with LC_ALL=C.UTF-8 workaround applied for grep -P).

No geometry code exists yet - the phase constraint "conventions codified BEFORE any geometry code is written" holds.

The one human-verification item (Rhino GUI smoke test) is informational; it does not block the phase from being marked passed, as the tooling and documentation are fully in place.

---

_Verified: 2026-04-28_
_Verifier: Claude (gsd-verifier)_
