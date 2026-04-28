# Roadmap: Living Fibers GH Plugin

**Created:** 2026-04-28
**Granularity:** standard
**Mode:** yolo (parallel: true)
**Core Value:** Eine Plan-Kurve rein -> Toolpaths mit modulierten Geschwindigkeiten raus.

## Phases

- [x] **Phase 1: Foundation + Conventions** - Style guards, sync conventions, Rhino-version pin, .gh size pre-commit, MACHINE_SETUP.md (completed 2026-04-28)
- [ ] **Phase 2: Form Generation + Fin Catalog** - Plan-curve to lofted wave-fin family with numbered DataTree catalog
- [ ] **Phase 3: Unroll + Flat Patterns** - Per-fin flatten with distortion heatmap and kink detection
- [ ] **Phase 4: Material Quantification** - m^2 calculation, roll-width grouping, cut list (parallel-safe with Phase 5)
- [ ] **Phase 5: Curvature Analysis + 3D-to-2D Mapping** - 3D curvature sampling and UV-bridge to flat patterns (parallel-safe with Phase 4)
- [ ] **Phase 6: Toolpath + Speed Modulation** - Contour toolpath with curvature-driven speed, vendor-neutral (Plane, speed) output
- [ ] **Phase 7: Demo + Integration** - Three demo .gh files end-to-end + README

## Parallelization Note

**Phases 4 and 5 can run in parallel.** Material Quantification (Phase 4) is independent of Curvature Analysis (Phase 5); both depend only on Phase 3 (Unroll) output. Phase 6 (Toolpath) requires Phase 5 (curvature data on flat) but does NOT require Phase 4. With `parallel: true` config, Phases 4 and 5 may be planned/executed concurrently.

Critical path: 1 -> 2 -> 3 -> 5 -> 6 -> 7. Phase 4 sits off-spine.

## Phase Details

### Phase 1: Foundation + Conventions
**Goal**: Project conventions, style guards, and machine setup are codified before any geometry code is written.
**Depends on**: Nothing (first phase)
**Requirements**: FOUND-01, FOUND-02, FOUND-03, FOUND-04, FOUND-05
**Success Criteria** (what must be TRUE):
  1. A new collaborator can clone the repo, follow `MACHINE_SETUP.md`, and reach a working Rhino 8 + Grasshopper environment with correct paths
  2. The C# style guide (ASCII-only, `ref object`, no `out var`, no pattern matching) is documented as a referenceable file and a lint script flags violations before commit
  3. `templates/`, `projects/living-fibers/`, `demo/` directory structure exists; new scripts get saved into both `templates/` AND `projects/living-fibers/` automatically (or by documented rule)
  4. A pre-commit check warns when `.gh` files exceed a size threshold (internalized-geometry bloat prevention)
**Plans**: 2 plans
  - [x] 01-01-PLAN.md - Directory scaffold + STYLE.md + MACHINE_SETUP.md + CONTRIBUTING.md (FOUND-01, FOUND-02, FOUND-03)
  - [x] 01-02-PLAN.md - Pre-commit hook with C# style lint + .gh size check (FOUND-04, FOUND-05)

### Phase 2: Form Generation + Fin Catalog
**Goal**: User can drive any plan curve into a numbered family of lofted wave-fin surfaces with Graph-Mapper-modulated parameters, inspectable in Rhino viewport.
**Depends on**: Phase 1
**Requirements**: FORM-01, FORM-02, FORM-03, FORM-04, FORM-05, FORM-06, FORM-07, FORM-08, CAT-01, CAT-02, CAT-03
**Success Criteria** (what must be TRUE):
  1. User feeds an open, curved, or closed plan curve and receives a list of lofted fin Breps; works for all three demo curve types (straight line, S-curve, half-circle/closed)
  2. Z-height, frequency, and amplitude are independent inputs and each accepts Graph-Mapper modulation along curve parameter t
  3. Loft sanity-check component flags twisted/invalid fins via runtime warnings (no silent twist downstream)
  4. Fin catalog emits a DataTree of fins with path schema `{fin_index}` and renders numeric ID tags in the Rhino viewport for every fin
  5. Per-fin metadata travels in parallel trees with identical path schema (no custom IGH_Goo)
**Plans**: 4 plans
  - [x] 02-01-PLAN.md - Curve sampling + parameter modulation primitives + demo curves (FORM-02, FORM-05 helper, FORM-08 helper)
  - [x] 02-02-PLAN.md - Wave-line + degree-1 V loft + twist sanity check (FORM-03, FORM-04, FORM-06)
  - [ ] 02-03-PLAN.md - Linear array (sets {fin_index}) + catalog + parallel metadata + viewport tags (FORM-07, CAT-01, CAT-02, CAT-03)
  - [ ] 02-04-PLAN.md - Smoke-test wiring spec + three-curve verification checklist (FORM-01, FORM-08)

### Phase 3: Unroll + Flat Patterns
**Goal**: Each fin is flattened to a 2D pattern with visible distortion and kink data; tree path schema preserves fin identity through the unroll.
**Depends on**: Phase 2
**Requirements**: UNROLL-01, UNROLL-02, UNROLL-03, UNROLL-04, UNROLL-05
**Success Criteria** (what must be TRUE):
  1. Every fin from Phase 2 produces a flat 2D Brep on the corresponding `{fin_index}` branch
  2. Distortion heatmap is a first-class output, visible per fin, and color-codes per-point unroll error
  3. Per-sample data uses path schema `{fin_index; sample_index}` and never collapses fin identity through Flatten
  4. Kink edges are detected and emitted as overlay polylines on the flat pattern
  5. When per-point distortion exceeds the configured threshold, the affected fin is marked in the output (warning balloon + flag)
**Plans**: TBD

### Phase 4: Material Quantification
**Goal**: Studio can read off total felt area, area grouped by roll width, and a cut list in m^2 / mm directly from the flat patterns.
**Depends on**: Phase 3 (parallel-safe with Phase 5)
**Requirements**: MAT-01, MAT-02, MAT-03
**Success Criteria** (what must be TRUE):
  1. Total felt area (m^2) and per-fin area are output for every solve
  2. User can supply a list of available roll widths (mm) and fins are grouped by smallest fitting width with per-width totals
  3. A text/CSV-formatted cut list (Fin-ID, Width, Height, Area) is emitted, ready to paste into a print-shop email
**Plans**: TBD

### Phase 5: Curvature Analysis + 3D-to-2D Mapping
**Goal**: 3D surface curvature is sampled on the source Brep and faithfully transported to flat-pattern coordinates via UV correspondence; re-roll validation passes.
**Depends on**: Phase 3 (parallel-safe with Phase 4)
**Requirements**: CURV-01, CURV-02, CURV-03, CURV-04
**Success Criteria** (what must be TRUE):
  1. Curvature is sampled exclusively on the 3D source Brep (NEVER on flat polylines), with mean / Gaussian / principal curvature scalars accessible
  2. Each flat-pattern point carries the corresponding 3D curvature scalar via stored UV correspondence
  3. Re-roll validation component confirms 2D->3D back-projection matches original positions within 5% positional error on all three demo curves
  4. Curvature heatmap renders on the flat pattern (visual sanity check; not the data source)
**Plans**: TBD

### Phase 6: Toolpath + Speed Modulation
**Goal**: Flat patterns produce contour toolpaths with per-point curvature-modulated speed, output as vendor-neutral parallel `(List<Plane>, List<double>)` trees consumable by Robot Components or visose/Robots.
**Depends on**: Phase 5 (curvature on flat). Does NOT depend on Phase 4.
**Requirements**: TOOL-01, TOOL-02, TOOL-03, TOOL-04, TOOL-05, TOOL-06
**Success Criteria** (what must be TRUE):
  1. Contour toolpath polylines are generated on every flat pattern with configurable density; dash-pattern overlay available
  2. Per-point speed is computed from the carried curvature scalar via a tunable mapping function (linear / inverse / Graph-Mapper-driven)
  3. Output is two parallel DataTrees: `List<Plane>` (frames, with non-trivial tool-X to avoid singularities) and `List<double>` (speed in mm/s), with identical path schema
  4. A constant-speed baseline mode is selectable as a parameter for A/B calibration tests
  5. Output is consumable by both Robot Components and visose/Robots without modification (vendor-neutral)
**Plans**: TBD

### Phase 7: Demo + Integration
**Goal**: Three end-to-end demo `.gh` files run the full pipeline for each canonical plan-curve archetype; repo README explains the pipeline and points at the demos.
**Depends on**: Phase 6
**Requirements**: DEMO-01, DEMO-02, DEMO-03, DEMO-04
**Success Criteria** (what must be TRUE):
  1. `demo/demo_straight.gh` runs end-to-end (plan curve -> fins -> unroll -> material -> curvature -> toolpath -> (Plane, speed)) on a straight line (room-divider use case)
  2. `demo/demo_s_curve.gh` runs end-to-end on an S-curve (organic wall use case)
  3. `demo/demo_closed.gh` runs end-to-end on a half-circle / closed curve (cave/cabin use case)
  4. `README.md` at repo root explains the six-stage pipeline and links to the three demo files
**Plans**: TBD

## Progress Table

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Foundation + Conventions | 0/2 | Planned | - |
| 2. Form Generation + Fin Catalog | 0/4 | Planned | - |
| 3. Unroll + Flat Patterns | 0/0 | Not started | - |
| 4. Material Quantification | 0/0 | Not started | - |
| 5. Curvature Analysis + 3D-to-2D Mapping | 0/0 | Not started | - |
| 6. Toolpath + Speed Modulation | 0/0 | Not started | - |
| 7. Demo + Integration | 0/0 | Not started | - |

## Coverage

- v1 requirements: 38 total
- Mapped to phases: 38
- Unmapped: 0

## Out of Scope (v2 / Deferred)

- GHA-01..04: Compiled `.gha` plugin + Yak distribution
- ROBO-01..04: Robot export (ABB IRB 6700, RAPID, Robot Components integration)
- ADV-01..03: Zigzag/spiral toolpaths, 2D nesting, speed color-coding visualization

---
*Roadmap created: 2026-04-28*
