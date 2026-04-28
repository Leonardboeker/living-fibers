---
phase: 02-form-generation-fin-catalog
plan: 03
status: complete
date: 2026-04-28
requirements: [FORM-07, CAT-01, CAT-02, CAT-03]
subsystem: form-generation
tags: [datatree, fin-index-schema, catalog, parallel-trees, text-dot, pitfall-3]
dependency_graph:
  requires:
    - lf_fin_loft_V1.F (Plan 02-02, FLAT List<Brep>)
  provides:
    - lf_fin_array_V1 (F: DataTree<Brep> with {fin_index}, Idx: List<int>)
    - lf_fin_catalog_V1 (Cat: DataTree<Brep>, Labels: DataTree<string>, Count: int)
    - lf_fin_metadata_V1 (Srf: DataTree<Surface>, Idx: DataTree<int>, BBox: DataTree<Box>)
    - lf_fin_index_tags_V1 (T: DataTree<TextDot>)
  affects:
    - "All Phase 3+ components inherit the {fin_index} schema set here in lf_fin_array_V1"
tech_stack:
  added: []
  patterns:
    - "DataTree<T> + GH_Path(int) for {fin_index} branch schema"
    - "Parallel trees for side-channel metadata (no IGH_Goo)"
    - "Schema set ONCE in lf_fin_array_V1; downstream uses fin_tree.Path(i) to inherit"
    - "Cull-Pattern via modulo cycle on cull_pattern[i % count]"
    - "Null fins kept as null entries in their branch (no skip)"
key_files:
  created:
    - templates/lf_fin_array_V1.cs
    - projects/living-fibers/lf_fin_array_V1.cs
    - templates/lf_fin_catalog_V1.cs
    - projects/living-fibers/lf_fin_catalog_V1.cs
    - templates/lf_fin_metadata_V1.cs
    - projects/living-fibers/lf_fin_metadata_V1.cs
    - templates/lf_fin_index_tags_V1.cs
    - projects/living-fibers/lf_fin_index_tags_V1.cs
  modified: []
decisions:
  - "{fin_index} DataTree path schema is set in lf_fin_array_V1 ONLY. Catalog/Metadata/Tags inherit via fin_tree.Path(i). Pitfall #3 closed."
  - "Per-fin metadata travels in PARALLEL DataTrees (Surface/int/Box), not via custom IGH_Goo. ARCHITECTURE.md anti-pattern 2."
  - "Null fins keep their branch (null entry) so {fin_index} stays contiguous and downstream Cull-Index based on Plan 02-02's twist Bad list works deterministically."
  - "TextDot anchor default = 1 (bbox top-center) for viewport readability over bbox center."
metrics:
  tasks_completed: 3
  files_created: 8
  commits: 3
---

# Phase 02 Plan 03: Fin array + catalog + metadata + index-tags Summary

Closes Phase 2 by converting the FLAT `List<Brep>` from Plan 02-02 into the canonical `DataTree<Brep>` keyed by `{fin_index}`, plus parallel metadata trees and viewport TextDot tags. This plan owns the DataTree path-schema contract that every Phase 3-7 component inherits.

## What was built

Four C# Script Components, each saved in parallel under `templates/` and `projects/living-fibers/` (8 files total).

### I/O signatures

| Component | Inputs | Outputs |
|---|---|---|
| `lf_fin_array_V1` | `fins: List<Brep>`, `cull_pattern: List<bool>`, `max_count: int` | `F: DataTree<Brep>`, `Idx: List<int>` |
| `lf_fin_catalog_V1` | `fin_tree: DataTree<Brep>` | `Cat: DataTree<Brep>`, `Labels: DataTree<string>`, `Count: int` |
| `lf_fin_metadata_V1` | `fin_tree: DataTree<Brep>` | `Srf: DataTree<Surface>`, `Idx: DataTree<int>`, `BBox: DataTree<Box>` |
| `lf_fin_index_tags_V1` | `fin_tree: DataTree<Brep>`, `anchor: int` | `T: DataTree<TextDot>` |

## Defaults

- `lf_fin_array_V1.cull_pattern` = `{ true, false }` (alternating) when input is null/empty
- `lf_fin_array_V1.max_count` = 13 (per CONTEXT.md Linear-Array Count Default; <= 0 disables the cap)
- `lf_fin_index_tags_V1.anchor` = 1 (bbox top-center; 0 = bbox center)

## Schema Contract (for Phase 3+ consumers)

- Per-fin trees: `DataTree<Brep>` with `GH_Path(fin_index)` (a single integer branch path).
  Set ONCE in `lf_fin_array_V1`. Downstream MUST inherit via `fin_tree.Path(i)` -- never re-index.
- Per-sample-on-fin trees (Phase 3): will use `GH_Path(fin_index, sample_index)` (two integers).
  This nests under each fin's `{fin_index}` branch.
- Side-channel metadata: parallel `DataTree<T>` with identical paths; NO `IGH_Goo` wrappers.

## Notes for downstream plans

- **Plan 02-04 (smoke-test wiring):** `lf_fin_catalog_V1.Cat` is the canonical fin output. Wire any Phase 3 unroll component to `Cat` (or directly to `lf_fin_array_V1.F` -- they are the same tree).
- **Plan 02-04:** Combine `lf_loft_twist_check_V1.Bad` (Plan 02-02) with `Cull Index` BEFORE feeding `lf_fin_array_V1.fins` if you want twist-free fins in the catalog. Order: loft -> twist-check -> cull-bad -> array -> catalog.
- **Phase 3 (Unroll):** Iterate `for (int i = 0; i < fin_tree.BranchCount; i++)` and use `GH_Path p = fin_tree.Path(i)` for the unrolled-pattern branch path. Add a `sample_index` integer to nest per-sample data: `new GH_Path(fin_idx, sample_idx)`.

## Commits

- `1a70f7e`: feat(02-03): add lf_fin_array_V1 (FORM-07) - sets {fin_index} DataTree schema
- `0d67758`: feat(02-03): add lf_fin_catalog_V1 + lf_fin_metadata_V1 (CAT-01, CAT-02)
- `a7a5f27`: feat(02-03): add lf_fin_index_tags_V1 (CAT-03)

## Deviations from Plan

**1. [Rule 1 - Bug] Reworded comment to satisfy lint pattern-match check**
- **Found during:** Task 1
- **Issue:** The comment "a fin Brep that is null is STILL kept" tripped the linter's pattern-match regex (`is +[A-Z][A-Za-z0-9_]+ +[a-z_]...` matches `is STILL kept`).
- **Fix:** Reworded to "a null fin Brep stays in the tree as a null entry on its own branch -- empty branches are NOT skipped".
- **Files modified:** `templates/lf_fin_array_V1.cs`, `projects/living-fibers/lf_fin_array_V1.cs`
- **Commit:** `1a70f7e` (single commit; no separate fix commit needed since it was caught before commit).

This is the same class of comment-rewording deviation noted in 02-01-SUMMARY for the "no out var" rule. Future component headers should pre-emptively avoid the regex shapes the linter forbids in code (the linter does not exclude comments).

## Verification

- 8 .cs files exist (4 components x 2 paths)
- All four pairs byte-identical (`diff -q` clean)
- Lint passes on all 8 (`bash scripts/lint-csharp.sh ...`)
- `{fin_index}` schema set in `lf_fin_array_V1` (`new GH_Path(branch)`), inherited via `fin_tree.Path(i)` in catalog/metadata/tags
- No IGH_Goo class definitions (`grep -E "class.*: GH_"` returns empty across the 8 files)

## Self-Check

- [x] All 4 components saved in BOTH `templates/` and `projects/living-fibers/`, byte-identical
- [x] All 8 .cs files lint-clean
- [x] `lf_fin_array_V1` contains `new DataTree<Brep>()` and `new GH_Path(branch)`
- [x] `lf_fin_array_V1` default cull pattern `{ true, false }` and max_count default 13 (in header)
- [x] `lf_fin_catalog_V1` contains `"fin_"` label prefix, passes through `Cat = (object)fin_tree`
- [x] `lf_fin_metadata_V1` contains `fin_tree.Path(i)` reused for all three trees, no class definitions
- [x] `lf_fin_index_tags_V1` contains `new TextDot(`, honors `anchor == 1` vs else
- [x] All 3 commits exist (`1a70f7e`, `0d67758`, `a7a5f27`)

## Self-Check: PASSED
