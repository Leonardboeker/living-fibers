# Research Summary: Living Fibers GH Plugin

## Executive Summary

Grasshopper C# script-component pack (later compiled `.gha`) that transforms a plan curve into a family of wave-fin felt lamellae, unrolls them to flat cut patterns, analyzes surface curvature, and emits modulated-speed toolpaths as `(Plane, speed)` tuples for downstream robot-plugin consumption. The pipeline sits at the intersection of three established GH niches (parametric form generation, surface unroll/fabrication, toolpath generation) but has a narrow original contribution — mapping 3D surface differential geometry to dry-needle felting speed, an IAAC research thesis with no public prior art.

Build the six-stage pipeline incrementally (Form-Gen → Catalog → Unroll → Material → Curvature → Toolpath). ~22 atomic components total; ~6 are thin adapters over existing `55_C#_GH_Editor` scripts; ~16 are new code. Real new code concentrates in four components: wave-fin loft assembler, curvature-to-flat-pattern UV bridge, speed modulation function, toolpath frame packer. ASCII / `ref object` / no-modern-C# style guide is non-negotiable.

Three highest-risk areas:
1. Loft seam/twist on wave-fin surfaces — must be caught in Phase 2 (form-gen)
2. 3D-to-2D curvature transport across the unroll transform — architecturally novel, no prior art in existing library
3. Grasshopper DataTree path schema — set at Phase 2 (`{fin_index}` / `{fin_index; sample_index}`), never deviate

## Key Findings

### Stack
- **MVP**: Rhino 8.20+ Roslyn C# Script, RhinoCommon (bundled), zero NuGet, zero build step
- **Reuse**: 6 existing `55_C#_GH_Editor` scripts drop in unchanged as adapters (unroll, curvature, kink, dash-pattern)
- **Deferred .gha**: `net7.0` + `dotnet new grasshopper` + Yak distribution
- **Deferred robot**: Robot Components v4.1.0 (ABB-native RAPID/IRC5) primary; visose/Robots (MIT) backup
- **Style constraints** (project-imposed, non-negotiable): ASCII-only, no `out var`, no pattern matching, `ref object` outputs

### Features — Critical Path
`Plan-Curve → Wave-Fins → Unroll → Curvature (3D-to-flat via UV) → Toolpath → (Plane, speed)`

**Must have (Term-3 scope):** plan curve input, two-phase-wave + loft, Z/amplitude/frequency parameters with Graph-Mapper modulation, numbered fin catalog, unroll with distortion heatmap, curvature analysis with UV-transport to flat, contour toolpath with speed modulation, m² quantification, three demo `.gh` files (line / S-curve / semicircle).

**Differentiator (research bet):** curvature-to-felting-speed scalar mapping, solved end-to-end from 3D Brep through unroll transform to flat-pattern toolpath vertex. No public prior art.

**Anti-features (enforced by PROJECT.md):** no RAPID export, no full 2D nesting, no Felt-It cave baked in, no mega-components, no mode-switch flags inside one component.

### Architecture
- Six-stage linear pipeline, ~22 atomic components
- Path schema: `{fin_index}` for per-fin branches, `{fin_index; sample_index}` for per-fin samples
- 6 components = adapters over existing scripts; 16 = new code
- **Risk point:** `lf_curvature_to_flat_map_V1` — UV correspondence through approximate unroll transform; no existing script covers this
- Three demo `.gh` files = regression test suite (no canonical GH unit-test framework)

### Pitfalls (Top 5, all BLOCKER)
1. **Loft seam/twist** → catch in Phase 2 with sanity-check component; cascades downstream
2. **DataTree premature Flatten** → set path schema at Phase 2, never deviate
3. **Curvature sampled on flat geometry** → destroys core value; always sample on 3D source Brep, carry UV through
4. **Non-developable fin unroll** → distortion heatmap as first-class output, warn on threshold; design fins as ruled surfaces (degree-1 V loft) where possible
5. **Modern C# style drift** → grep lint before commit; ASCII / `ref object` / no-`out var` before any geometry code

## Roadmap Implications

Suggested phases: **8**

1. **Foundation + Conventions** — Style guards, sync conventions, Rhino-version pin, `.gh` size pre-commit, MACHINE_SETUP.md. Codify BLOCKERs before any geometry code.
2. **Form Generation + Fin Catalog (Stages 1+2)** — Walking skeleton. Sets DataTree path schema. Must pass all 3 demo curves.
3. **Unroll + Flat Patterns (Stage 3)** — Drop-in adapters; distortion heatmap first-class.
4. **Material Quantification (Stage 4)** — Independent of critical path; delivers usable studio demo (cut list + m²) before toolpaths.
5. **Curvature Analysis + 3D-to-2D Mapping (Stage 5)** — Architectural risk; novel UV-bridge component; research task.
6. **Toolpath + Speed Modulation (Stage 6)** — Final critical-path stage; locks `(Plane, speed)` output; constant-speed baseline for calibration A/B.
7. **Integration Demo + Three Demo Files** — Regression suite; blocked on prior; mechanical wiring.
8. **Compiled `.gha` + Yak Distribution (Deferred)** — After MVP validated in studio use.

## Research Flags

**Needs `/gsd:research-phase`:**
- **Phase 5 (Curvature mapping)** — How to carry UV samples through `surface_flatten_distortion_V1`'s transform and back-project to flat coords; validate via "re-roll" positional error test (<5% threshold).
- **Phase 6 (Speed modulation)** — Plausible speed range (mm/s) for IRB 6700 dry-needle felting; mapping function shape (linear / inverse / sigmoid).

**Standard patterns (skip research-phase):** Phases 1, 2, 3, 4, 7, 8.

## Confidence

Overall: **HIGH** for MVP scope. **MEDIUM** for the curvature-to-speed research thesis (explicitly accepted as unvalidated in PROJECT.md Key Decisions).

**Gaps:**
- `lf_curvature_to_flat_map_V1` implementation — no prior art; research before Phase 5
- Speed calibration range (mm/s) — empirically unknown; design for tunability from Phase 6
- IRB 6700 preinstall in Robot Components v4.1.0 — unverified for this specific model; one-time check at robot phase start
- Felt roll standard widths — confirm with Catalan wool supplier before Phase 4
