---
phase: 01-foundation-conventions
plan: 02
subsystem: infra
tags: [tooling, git-hooks, lint, csharp, gh-files, posix-bash]

requires: [01-01]
provides:
  - "C# style linter (scripts/lint-csharp.sh) enforcing docs/STYLE.md"
  - ".gh size check (scripts/check-gh-size.sh) warning above 5 MB"
  - "Pre-commit hook (.githooks/pre-commit) blocking on lint, warning on size"
  - "One-shot hook installer (scripts/install-hooks.sh)"
affects: [02, 03, 04, 05, 06, 07]

tech-stack:
  added: []
  patterns:
    - "POSIX bash + grep (-E and -P with LC_ALL=C.UTF-8) for portability under Git for Windows"
    - "Production lint scope is templates/ + projects/living-fibers/ only - test fixtures excluded"
    - "Hooks installed via git config core.hooksPath=.githooks (per-clone, idempotent)"
    - "Self-tests live next to the scripts they cover (scripts/test-*.sh)"

key-files:
  created:
    - "scripts/lint-csharp.sh"
    - "scripts/check-gh-size.sh"
    - "scripts/install-hooks.sh"
    - "scripts/test-lint.sh"
    - "scripts/test-gh-size.sh"
    - "scripts/test-fixtures/lint-good.cs"
    - "scripts/test-fixtures/lint-bad.cs"
    - ".githooks/pre-commit"
    - ".gitignore"
  modified: []

key-decisions:
  - "Use LC_ALL=C.UTF-8 for grep -P non-ASCII detection (Git for Windows refuses -P with LC_ALL=C; default empty locale also rejected)"
  - "Lint scope restricted to staged .cs under templates/ or projects/living-fibers/ - excludes scripts/test-fixtures/ which intentionally violates STYLE.md"
  - ".gitignore was previously untracked; this plan adds it to git history (additive, no entries removed)"
  - "Hooks live in .githooks/ (in-repo) rather than .git/hooks/; pointed at via core.hooksPath so they survive clones"

patterns-established:
  - "Self-test scripts use mktemp -d + trap cleanup for ephemeral fixtures"
  - "Hook scope filter pattern: grep -E '^(templates/|projects/living-fibers/)' on staged paths"
  - "Warn-only checks emit to stderr and exit 0; blocking checks emit to stdout and exit 1"

requirements-completed: [FOUND-04, FOUND-05]

duration: ~6min
completed: 2026-04-28
---

# Phase 01 Plan 02: Pre-commit Hook with C# Style Lint and .gh Size Check Summary

**Pre-commit hook now blocks commits with non-ASCII / out var / pattern matching / switch expressions / record types / dollar-string / raw string violations in staged .cs files (templates + project copies), and warns when staged .gh files exceed 5 MB.**

## Performance

- **Duration:** ~6 min
- **Started:** 2026-04-28T13:59:02Z
- **Completed:** 2026-04-28T14:05:00Z (approx)
- **Tasks:** 3
- **Files created:** 9

## Accomplishments

- FOUND-05 satisfied: lint script greps every forbidden STYLE.md pattern, exits non-zero on hits; self-test confirms each of the 7 categories fires (non-ascii, out var, pattern-match, switch-expr, record, dollar-string, raw-string).
- FOUND-04 satisfied: .gh size check warns above 5 MB, never blocks; threshold tunable via GH_WARN_BYTES env var; self-test confirms warn/no-warn/skip/threshold behaviour.
- Pre-commit hook integrates both scripts and confirmed end-to-end: a deliberately-bad .cs in templates/ blocks the commit; a 6 MB .gh in demo/ prints WARN but commit goes through.
- Installer is one command (`bash scripts/install-hooks.sh`) and idempotent.

## Task Commits

1. **Task 1: lint script + fixtures + self-test** - `3f8a55e` (feat)
2. **Task 2: gh-size check + self-test** - `dda0997` (feat)
3. **Task 3: pre-commit hook + installer + .gitignore** - `7aa839f` (feat)

## Files Created

- `scripts/lint-csharp.sh` (66 lines) - 7-category C# style linter, POSIX bash, grep-based.
- `scripts/check-gh-size.sh` (37 lines) - warn-only .gh size check, configurable via GH_WARN_BYTES.
- `scripts/install-hooks.sh` (24 lines) - idempotent installer, sets core.hooksPath and chmod+x's all entry points.
- `scripts/test-lint.sh` (34 lines) - self-test, asserts every violation category fires.
- `scripts/test-gh-size.sh` (54 lines) - self-test with mktemp + dd, covers tiny/big/non-gh/custom-threshold/exit-code paths.
- `scripts/test-fixtures/lint-good.cs` - clean RunScript skeleton (passes lint).
- `scripts/test-fixtures/lint-bad.cs` - intentionally violates every rule (real `é` byte 0xC3 0xA9 included; do NOT paste into Rhino).
- `.githooks/pre-commit` (35 lines) - reads `git diff --cached`, filters to templates/+projects/living-fibers/ for .cs, all paths for .gh, delegates to the two scripts.
- `.gitignore` (45 lines) - was previously untracked; now committed with the existing entries plus a comment block explaining lint fixtures.

## Self-test invocation

```
bash scripts/test-lint.sh        # -> lint-csharp.sh: all tests passed
bash scripts/test-gh-size.sh     # -> check-gh-size.sh: all tests passed
bash scripts/install-hooks.sh    # -> Hooks installed.
```

End-to-end (manual):

```
cp scripts/test-fixtures/lint-bad.cs templates/probe-bad_V1.cs
git add -f templates/probe-bad_V1.cs
git commit -m "should fail"      # -> blocked, exit 1, "commit blocked"
git reset HEAD templates/probe-bad_V1.cs && rm templates/probe-bad_V1.cs

dd if=/dev/zero of=demo/probe.gh bs=1024 count=6144
git add -f demo/probe.gh
git commit -m "test warn"        # -> WARN printed, commit succeeds
```

Both end-to-end scenarios were run during execution and verified.

## Decisions Made

- **LC_ALL=C.UTF-8 for non-ASCII grep:** Git for Windows' grep refuses `-P` under `LC_ALL=C` ("supports only unibyte and UTF-8 locales") and also refuses it under the empty default locale on this machine. `C.UTF-8` is the smallest portable UTF-8 locale that works. Documented inline in `lint-csharp.sh`.
- **Lint scope filter (templates/ + projects/living-fibers/ only):** without this, the `scripts/test-fixtures/lint-bad.cs` we just committed would block every future commit that touched it. Filter applied in the pre-commit hook (not the lint script) so direct invocations of `scripts/lint-csharp.sh` on arbitrary paths still work.
- **`.gitignore` adopted into git rather than appended-only:** the plan said "preserve content, append our additions", but the file was actually untracked when this plan started (Plan 01-01 left it as a working-tree file). Committing it now plus appending the lint-fixture note is strictly additive (no original entry removed) and the only way to make the rule survive clones.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] grep -P locale error on Git for Windows**
- **Found during:** Task 1 (writing lint script).
- **Issue:** Plan specified `LC_ALL=C grep -nP '[^\x00-\x7F]'` to detect non-ASCII bytes. On this Git for Windows install that produces: `grep: -P supports only unibyte and UTF-8 locales`. Same error with empty locale.
- **Fix:** Use `LC_ALL=C.UTF-8 grep -nP '[^\x00-\x7F]'`. Verified working on the bad fixture.
- **Files modified:** `scripts/lint-csharp.sh` (inline comment documents the why).
- **Committed in:** `3f8a55e` (Task 1 commit, not separate).

**2. [Rule 2 - Critical functionality] Lint scope filter to exclude test fixtures**
- **Found during:** Task 3 (designing the pre-commit hook).
- **Issue:** The intentionally-dirty `scripts/test-fixtures/lint-bad.cs` was committed in Task 1. Without a scope filter, ANY future commit that touched that file would have the lint hook flag 7 violations and block.
- **Fix:** The pre-commit hook filters `.cs` candidates with `grep -E '^(templates/|projects/living-fibers/)'` before invoking the lint. Direct invocations of `scripts/lint-csharp.sh` (and the self-test) still scan the fixtures - that is the right behaviour for the linter as a tool.
- **Files modified:** `.githooks/pre-commit`.
- **Committed in:** `7aa839f` (Task 3 commit, not separate).

**3. [Rule 3 - Blocking] `.gitignore` was untracked, not committed by Plan 01-01**
- **Found during:** Task 3 (planning the .gitignore append).
- **Issue:** Plan assumed `.gitignore` was already tracked; it wasn't. Appending without `git add` would have left both the original entries and the addition out of git.
- **Fix:** `git add .gitignore` then commit. All Plan 01-01 entries preserved; only additive change is the lint-fixture comment block.
- **Files modified:** `.gitignore`.
- **Committed in:** `7aa839f` (Task 3 commit).

---

**Total deviations:** 3 auto-fixed (1 Rule 3 environment, 1 Rule 2 scope safety, 1 Rule 3 untracked-file recovery).
**Impact on plan:** None on outcome. All three were necessary for the plan to actually deliver its stated end state on this machine.

## Probe artifact cleanup

End-to-end test created two probe artifacts that were cleaned up before SUMMARY.md was written:

- `templates/probe-bad_V1.cs` - removed after verifying hook blocks (it was never committed; `git reset HEAD` + `rm`).
- `demo/probe.gh` - removed after verifying hook warns. The intermediate test commit `96b27df` was undone with `git reset --soft HEAD~1` and the file deleted from the working tree. Verified via `ls demo/` returning empty and `git log` showing `dda0997` as the previous tip before the (now reverted) probe commit.

## Issues Encountered

None beyond the three auto-fixed deviations above.

## User Setup Required

After pulling this commit on a fresh clone, each developer must run **once**:

```
bash scripts/install-hooks.sh
```

This points `core.hooksPath` at `.githooks/` for that clone. Without it, the hook does not run.

## Next Phase Readiness

Phase 01 is complete after this plan. Phase 02 (architecture / first geometry components) is unblocked:

- Style rules (FOUND-01) documented and now mechanically enforced (FOUND-05).
- Parallel-save rule (FOUND-02) documented; future enforcement is a follow-up if it becomes a problem.
- Rhino 8.20 minimum (FOUND-03) documented in MACHINE_SETUP.md.
- .gh bloat (FOUND-04) caught by the hook before it hits Synology sync.

No blockers.

## Self-Check: PASSED

Verified files exist:
- FOUND: scripts/lint-csharp.sh
- FOUND: scripts/check-gh-size.sh
- FOUND: scripts/install-hooks.sh
- FOUND: scripts/test-lint.sh
- FOUND: scripts/test-gh-size.sh
- FOUND: scripts/test-fixtures/lint-good.cs
- FOUND: scripts/test-fixtures/lint-bad.cs
- FOUND: .githooks/pre-commit
- FOUND: .gitignore

Verified commits exist:
- FOUND: 3f8a55e (Task 1)
- FOUND: dda0997 (Task 2)
- FOUND: 7aa839f (Task 3)

Verified end-to-end:
- bash scripts/test-lint.sh - PASS
- bash scripts/test-gh-size.sh - PASS
- bash scripts/install-hooks.sh - PASS, core.hooksPath = .githooks
- Hook blocks bad C# in templates/ - confirmed
- Hook warns (does not block) on >5 MB .gh - confirmed
- Probe artifacts cleaned up - confirmed (demo/ empty, no temp .cs)

---
*Phase: 01-foundation-conventions*
*Completed: 2026-04-28*
