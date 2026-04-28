---
phase: 01-foundation-conventions
plan: 01
subsystem: infra
tags: [docs, conventions, csharp, rhino, grasshopper, synology]

requires: []
provides:
  - "Top-level directory scaffold (templates/, projects/living-fibers/, demo/, assets/, docs/)"
  - "C# style guide (docs/STYLE.md): ASCII-only, ref object, no out var, no pattern matching"
  - "Machine setup doc (docs/MACHINE_SETUP.md): Rhino 8.20 minimum pin, 09_Medien junction recovery"
  - "Contribution rules (docs/CONTRIBUTING.md): parallel-save rule, versioning, .gh size policy"
  - "README.md Plugin development section linking the three docs"
affects: [01-02, 02, 03, 04, 05, 06, 07]

tech-stack:
  added: []
  patterns:
    - "Parallel-save: every .cs lives in templates/ AND projects/living-fibers/"
    - "File-name versioning: _V1, _V2 suffix, never overwrite, never rename"
    - "ASCII-only source convention (Pitfall #1 prevention)"
    - "Plugin assets at repo root in assets/, never under 09_Medien (Pitfall #9 prevention)"

key-files:
  created:
    - "templates/.gitkeep"
    - "projects/living-fibers/.gitkeep"
    - "demo/.gitkeep"
    - "assets/.gitkeep"
    - "docs/.gitkeep"
    - "docs/STYLE.md"
    - "docs/MACHINE_SETUP.md"
    - "docs/CONTRIBUTING.md"
  modified:
    - "README.md"

key-decisions:
  - "Pinned minimum Rhino version at 8.20 (Roslyn skew on earlier 8.x per Pitfall #12)"
  - "Plugin-functional assets directory placed at repo root (assets/) outside Synology junction (09_Medien)"
  - "Docs in English (STYLE/MACHINE_SETUP/CONTRIBUTING) but README plugin section may use German prose per parent CLAUDE.md communication rule"
  - "Parallel-save rule explicitly written as one-line testable summary in CONTRIBUTING.md so a regex check catches divergence"

patterns-established:
  - "Convention docs live in docs/, are pure ASCII, and end with HTML generation-date comment"
  - "README is the single entry point linking all three convention docs"
  - "Per-task atomic commits scoped chore(01-01)/docs(01-01)"

requirements-completed: [FOUND-01, FOUND-02, FOUND-03]

duration: 3min
completed: 2026-04-28
---

# Phase 01 Plan 01: Foundation - Directory Scaffold + Convention Docs Summary

**Repo scaffolded with five top-level dirs (templates/, projects/living-fibers/, demo/, assets/, docs/) and three referenceable convention docs (STYLE, MACHINE_SETUP, CONTRIBUTING), all linked from a new Plugin development section in README.md.**

## Performance

- **Duration:** ~3 min
- **Started:** 2026-04-28T13:53:39Z
- **Completed:** 2026-04-28T13:56:47Z
- **Tasks:** 4
- **Files created/modified:** 9 (5 .gitkeep + 3 docs + README.md update)

## Accomplishments

- Locked C# style conventions in writing BEFORE any geometry code is written (FOUND-01)
- Documented parallel-save rule (templates/ AND projects/living-fibers/) in checkable form (FOUND-02)
- Pinned Rhino 8.20+ as minimum supported version with documented junction recovery procedure (FOUND-03)
- README is now the single discovery surface for new collaborators - one link tree to all three conventions

## Task Commits

Each task was committed atomically:

1. **Task 1: Directory scaffold** - `8217fe5` (chore)
2. **Task 2: docs/STYLE.md** - `2dbdb34` (docs)
3. **Task 3: docs/MACHINE_SETUP.md + docs/CONTRIBUTING.md** - `5a54531` (docs)
4. **Task 4: README.md plugin section** - `e840e15` (docs)

## Files Created/Modified

- `templates/.gitkeep` - placeholder for generic reusable C# scripts
- `projects/living-fibers/.gitkeep` - placeholder for project-specific copies (parallel-save target)
- `demo/.gitkeep` - placeholder for Phase 7 demo .gh files
- `assets/.gitkeep` - placeholder for plugin-functional assets (icons, manifest fragments) at repo root, outside 09_Medien
- `docs/.gitkeep` - placeholder for convention docs root
- `docs/STYLE.md` (86 lines) - C# style guide: hard rules, why (Pitfall #1, #2), RunScript skeleton, lint forward-reference, pointers
- `docs/MACHINE_SETUP.md` (88 lines) - Rhino 8.20 pin, 55_C#_GH_Editor reuse paths, 09_Medien junction recovery (cmd.exe mklink /J), assets-not-in-09_Medien rule, six-step smoke test
- `docs/CONTRIBUTING.md` (74 lines) - parallel-save rule (one-line summary + body), versioning, demo-vs-pipeline .gh size policy, asset placement, commit hygiene
- `README.md` - added Plugin development section: elevator pitch, directory map, links to three docs, status pointer to ROADMAP.md; preserved existing German Synology-template content untouched

## Decisions Made

- **Rhino 8.20 minimum pin** rather than 8.0 baseline: documented Roslyn-skew bug reports (Pitfall #12) make sub-8.20 untenable for collaborator handoff. Will be raised only with team consensus.
- **Plugin development section placed near top of README** (above the existing Synology-template Projekt-Steckbrief): new collaborators land on the plugin doc index first, but historic project metadata stays intact.
- **Docs in English; README plugin section in German prose** per parent CLAUDE.md "match the user's language" rule: docs are reference material that may be quoted by Claude across projects (English keeps them lingua-franca), but README is read first by Leo and the German-speaking team.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] CONTRIBUTING.md needed a one-line parallel-save summary for the regex check**
- **Found during:** Task 3 verification
- **Issue:** Plan acceptance criterion required `grep -cE 'templates/.*projects/living-fibers/' docs/CONTRIBUTING.md` to return >= 1, but the original prose split the two paths across separate bullet lines, so a single-line regex match never fired.
- **Fix:** Added a leading one-line summary `**Rule (one line):** Every \`.cs\` lives in \`templates/<name>_V<n>.cs\` AND \`projects/living-fibers/<name>_V<n>.cs\`.` directly under the section heading. Body content kept as-is.
- **Files modified:** docs/CONTRIBUTING.md
- **Verification:** `grep -cE 'templates/.*projects/living-fibers/' docs/CONTRIBUTING.md` returns 1; full Task 3 verify command passes.
- **Committed in:** `5a54531` (rolled into Task 3 commit, not separate)

---

**Total deviations:** 1 auto-fixed (Rule 3 blocking - acceptance criterion alignment)
**Impact on plan:** None. The fix made the acceptance criterion satisfiable without changing the documented content; net effect was clearer phrasing.

## Issues Encountered

None.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plan 01-02 (Pre-commit hook with C# style lint + .gh size check) is unblocked:

- `docs/STYLE.md` Section 4 forward-references `scripts/lint-csharp.sh` and lists the exact grep patterns the lint must check (`out var`, `is X x`, ` => `, `record `, `$"`, non-ASCII bytes).
- `docs/CONTRIBUTING.md` section 4 forward-references the .gh size threshold (5 MB warn).
- Both docs are pure ASCII so the lint script can self-test on them.

No blockers. Phase 1 final state on track for completion after 01-02.

## Self-Check: PASSED

Verified files exist:
- FOUND: templates/.gitkeep, projects/living-fibers/.gitkeep, demo/.gitkeep, assets/.gitkeep, docs/.gitkeep
- FOUND: docs/STYLE.md, docs/MACHINE_SETUP.md, docs/CONTRIBUTING.md
- FOUND: README.md (modified)

Verified commits exist:
- FOUND: 8217fe5 (Task 1)
- FOUND: 2dbdb34 (Task 2)
- FOUND: 5a54531 (Task 3)
- FOUND: e840e15 (Task 4)

Verified pure ASCII in docs/: confirmed (no non-ASCII bytes).

---
*Phase: 01-foundation-conventions*
*Completed: 2026-04-28*
