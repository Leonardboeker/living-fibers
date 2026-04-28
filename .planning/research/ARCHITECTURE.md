# Architecture Patterns — Living Fibers GH Plugin

**Domain:** Multi-stage parametric fabrication pipeline as a Grasshopper script-component pack (later compiled `.gha`)
**Researched:** 2026-04-28
**Overall confidence:** HIGH for GH conventions, decomposition, data-flow patterns; MEDIUM for testing strategies (no canonical GH unit-test framework exists — recommendations are community practice).

---

## Recommended Architecture

### Topology — Linear Pipeline with Six Stages

The pipeline is a strict left-to-right chain. Each stage takes typed geometry from the previous stage and emits typed geometry plus side-channel data (per-fin index, distortion field, curvature scalar, speed scalar). No back-edges, no cycles.

```
[Stage 1: Form-Gen]   [Stage 2: Fin-Catalog]  [Stage 3: Unroll]    [Stage 4: Material]   [Stage 5: Curvature]   [Stage 6: Toolpath]
Plan-Curve, Params -> Lofted Brep family   -> Indexed surfaces  -> Flat patterns      -> Per-fin m^2,         -> Polylines on flat   -> 3D-curvature scalar  -> (Plane, speed) tuples
                                                                   + distortion field    grouped by width        per point               on each polyline point     ready for robot consumer
```

Every stage exposes its intermediate output as a first-class GH parameter so the user can right-click, bake, preview, or branch off.

### Component Boundaries

The hard rule from PROJECT.md is **one task = one component**. Below each "stage" sits 3-7 atomic components. Cross-stage communication happens only through canonical GH datatypes: `Curve`, `Brep`, `Surface`, `Plane`, `double`, `int`, `string` — no custom IGH_Goo wrappers in the MVP.

| Stage | Component (script file) | In | Out | Reuses from `55_C#_GH_Editor` |
|-------|-------------------------|----|----|-------------------------------|
| **1. Form-Gen** | `lf_plan_curve_divide_V1` | Curve, int Count | Points (tree per t), Params (list of t) | — |
| | `lf_wave_profile_eval_V1` | t-list, Graph-Mapper amplitude, Graph-Mapper frequency, Graph-Mapper height | Heights, Amplitudes, Frequencies (lists) | — |
| | `lf_wave_lines_phased_V1` | Plan-Curve, Points, Heights, Amplitudes, phase-offset | Wave-PolyLine A, Wave-PolyLine B | — |
| | `lf_profile_scale_V1` | Wave A, Wave B, ScaleX, ScaleZ | Scaled profile curves | — |
| | `lf_loft_lamellas_V1` | Profile-curves array, Cull-Pattern, LoftCount | Lofted Breps (list), per-fin Plane | — |
| **2. Fin-Catalog** | `lf_fin_index_V1` | Lofted Breps | Indexed Breps, IndexLabels (text), Bounding Planes | — |
| | `lf_fin_preview_text_V1` | Indexed Breps, IndexLabels | Tagged display geometry | — |
| **3. Unroll** | `lf_fin_unroll_V1` | Brep (single fin) | Flat Brep, source-to-flat transform, distortion mesh | **`surface_flatten_distortion_V1`** |
| | `lf_fin_uv_spine_unroll_V1` (alt path) | Brep, spine-UV-direction | Flat Brep | **`surface_uv_spine_flatten_V1`** |
| | `lf_fin_kink_split_V1` | Flat Brep | Sub-patches list, kink-curves | **`surface_flatten_kink_lines_V1`**, **`surface_kink_detect_V1`** |
| **4. Material** | `lf_flat_area_V1` | Flat Breps | Area per fin (m^2), Sum (m^2) | — |
| | `lf_bahn_group_V1` | Flat Breps, Bahnbreite-list (e.g., 1500/2000mm) | Grouped indices per width, total per width | — |
| | `lf_bahn_layout_packing_V1` (optional) | Flat Breps, width | Packed layout rectangles | — |
| **5. Curvature-Analysis** | `lf_source_curvature_sample_V1` | Source Brep, sample-grid density | UV-sampled points, 3D curvature scalar per point | **`surface_curvature_mesh_V4`** |
| | `lf_curvature_to_flat_map_V1` | UV samples + 3D scalar, source-to-flat transform | Points on flat pattern, scalar value | — (new — bridges source-UV to flat coords) |
| | `lf_curvature_heatmap_V1` | Flat points, scalar | Color-mesh, legend | **`surface_curvature_heatmap_V1`** |
| **6. Toolpath** | `lf_toolpath_pattern_gen_V1` | Flat Brep, pattern-type (parallel / spiral / dash) | Polylines on flat | **`curve_dash_pattern_V2`** |
| | `lf_toolpath_sample_V1` | Polylines, step-distance | Sample points per polyline | — |
| | `lf_speed_from_curvature_V1` | Sample points, curvature scalar field, speed-min, speed-max, mapping curve | Per-point speed double | — |
| | `lf_toolpath_to_planes_V1` | Sample points, polyline tangents, flat normal | Frame planes per point | — |
| | `lf_toolpath_pack_V1` | Planes, speeds | `(Plane, speed)` tuples = final consumer-ready datatype | — |

**Total: ~22 atomic components.** That is granular but matches the "every step inspectable" mandate, and roughly half are existing scripts dropped in unchanged.

### Component-Naming Convention

`lf_<stage-noun>_<verb>_<V#>` — e.g., `lf_fin_unroll_V1`, `lf_toolpath_sample_V1`.

- `lf_` prefix isolates the project's components when many tabs are loaded.
- snake_case matches the existing `55_C#_GH_Editor` filenames (`surface_flatten_distortion_V1`).
- `_V1` suffix is the project's existing versioning convention — bump on breaking changes to In/Out signature.
- Inside the GH UI, the `Name` shown on the component reads `LF | Fin Unroll`; the `NickName` is `unroll`.

### Custom Tab Layout (Grasshopper Ribbon)

Single custom tab named **`Living Fibers`** with six panels matching the stages:

```
[Living Fibers]
  | 1 Form    | 2 Catalog | 3 Unroll | 4 Material | 5 Curvature | 6 Toolpath |
```

Tab and panel names are set inside each component (in compiled phase via `Category` / `SubCategory` properties of `GH_Component`; in script-pack phase via `GH_Cluster` user objects or just by file-organization convention). For the MVP all components live in user objects under one `LivingFibers` group folder under `%APPDATA%/Grasshopper/UserObjects/`.

---

## Data Flow

### Direction (one-way)

```
Plan-Curve  -->  Lofted Breps  -->  Indexed Fins  -->  Flat Patterns  -->  Toolpath Polylines  -->  (Plane, speed) tuples
                       |                                       \                  |
                       +--> per-fin Plane (frame)               +--> distortion   +--> 3D curvature scalar
                                                                     mesh              field on flat
```

### Tree-vs-List Decisions (the place this project will bleed)

Grasshopper data-matching is the #1 source of bugs in multi-stage pipelines. Decisions to fix up-front:

| Stage boundary | Structure | Why |
|----------------|-----------|-----|
| Plan-curve params (t) | **flat list** | One curve, N samples |
| Wave PolyLines | **flat list of two PolyLines** (A, B) | Two phase-offset curves |
| Lofted Breps (the fin family) | **flat list, length = fin count** | Each fin is independent — do NOT put on a tree branched by fin index, the index IS the list index |
| Per-fin curvature samples | **DataTree, branch path = `{fin_index}`** | Each fin has many samples; tree-branching by fin keeps fin-identity through downstream operations |
| Per-fin toolpath polylines | **DataTree, branch path = `{fin_index}`, items = polyline count per fin** | Same reason; preserves fin grouping |
| Final `(Plane, speed)` output | **two parallel DataTrees with identical paths** — one of `Plane`, one of `double` | Robot consumer plugins (Robot Components / visose Robots) iterate parallel structures; mismatched paths = silent wrong assignment |

**Rule:** any time a component fans out (1 input -> N outputs per input), it must add a branch level using `GH_Path.AppendElement`. Any time it joins/sums (N -> 1), it flattens within a branch but does not collapse the branch.

### Data-Matching Pitfalls (binding rules)

1. **Never call `Flatten` inside a component.** Let the user flatten if they want. Internal flattening hides fin identity and is the most common cause of "speed value attached to wrong fin" bugs.
2. **Never call `Graft` inside a component.** Grafting changes structure semantics; force the caller to do it explicitly upstream.
3. **Repeat = Longest List.** If a component has multiple list inputs (e.g., `Plan-Curve` count 1 vs `Heights` count 70), use `Longest` matching by repeating the shorter — same default behavior GH uses, and document it.
4. **Empty branch != null.** A fin with zero kinks must emit an empty branch at its index, not skip the index. Otherwise downstream fin-index alignment breaks.
5. **Persisted indices.** Once Stage 2 assigns a fin index, that integer travels with the data the rest of the way. Never re-index downstream.

---

## Build Order (Dependency Graph)

A roadmap-friendly order — earliest stages first, each unblocks the next.

```
Stage 1 (Form-Gen)       ──┐
                           ├──> Stage 2 (Catalog) ──> Stage 3 (Unroll) ──┐
                           │                                              │
                           │                                              ├──> Stage 5 (Curvature) ──> Stage 6 (Toolpath) ──> END
                           │                                              │
                           └──────────────────────────────────────────────┘
                                                  │
                                                  └──> Stage 4 (Material)  [parallel to 5]
```

**Critical path:** 1 -> 2 -> 3 -> 5 -> 6. Stage 4 (Material) is independent of the Curvature/Toolpath leg and can be developed in parallel — drop it in any phase without blocking the spine.

**Suggested phase ordering (for roadmap consumer):**

1. **Phase A — Form-Gen + Catalog (Stages 1+2).** Walking skeleton. Output: lofted fin family that previews correctly for all three demo curves (straight, S, closed). Reuses no existing scripts; all new code.
2. **Phase B — Unroll (Stage 3).** Drop in `surface_flatten_distortion_V1` and `surface_uv_spine_flatten_V1`. Wrap with thin `lf_fin_unroll_V1` + `lf_fin_uv_spine_unroll_V1` adapter components that take a single Brep, not a tree. Add `lf_fin_kink_split_V1` only after the simple path works.
3. **Phase C — Material (Stage 4).** Pure measurement, low risk, builds confidence and provides a usable demo deliverable for the studio review even before toolpath generation works.
4. **Phase D — Curvature mapping (Stage 5).** This is the trickiest stage: 3D curvature is sampled on the **source** Brep, but values must be transported onto the **flat** pattern via the unroll transform. The curvature heatmap on the source is "free" (existing script). The bridge `lf_curvature_to_flat_map_V1` is new and is the architectural risk point of the project — flag for deeper research before phase start.
5. **Phase E — Toolpath generation (Stage 6).** Builds on dash-pattern script for pattern generation, then layers speed mapping on top. Final output must be `(Plane, double)` parallel trees — not robot-plugin types — to keep Robot Components / visose-Robots consumer-agnostic.
6. **Phase F — Compile to `.gha` (deferred).** Only after the script-pack is validated in real use across all three demo curves. Convert each `lf_*_V1.cs` to a `GH_Component` subclass; reuse the same `RunScript` body verbatim inside `SolveInstance`.

---

## Patterns to Follow

### Pattern 1: Adapter-over-Existing-Script

**What:** Existing `55_C#_GH_Editor` scripts are pure-RhinoCommon and take e.g. a `Brep` and emit a `Brep` plus side data. They drop in unchanged. The Living Fibers components wrap them with thin "adapter" script files that conform to the `lf_*_V1` naming and add no logic — they just rename, document, and live in the LF UserObjects folder.

**When:** Always when reusing a `55_C#_GH_Editor` script. Never copy-paste-modify the original; reference it.

**Example file layout:**

```
templates/                                        # canonical .cs library (existing convention)
  lf_fin_unroll_V1.cs                             # NEW thin adapter — calls into the underlying body inline
projects/living-fibers/
  lf_fin_unroll_V1.cs                             # exact duplicate (per existing dual-save rule)
  source_scripts_referenced.md                    # explicit map: lf_fin_unroll_V1 wraps surface_flatten_distortion_V1
```

Inside the adapter the body is literally the existing script's `RunScript` body, with input/output names renamed to fit the LF pipeline. Bug fixes happen upstream in `55_C#_GH_Editor`, then are pulled forward.

### Pattern 2: Side-Channel Data via Parallel Trees

**What:** When a stage emits geometry plus a per-element scalar (curvature, speed, distortion), emit two outputs with **identical tree structure** rather than packing into a custom struct.

**When:** Any time per-point data accompanies per-point geometry.

**Why:** Native GH data-matching consumes parallel trees correctly. Custom IGH_Goo wrappers force consumers to deserialize and break compatibility with stock components like `Member Index`, `Tree Statistics`, `Path Mapper`.

### Pattern 3: Plane-Frame as the Toolpath Currency

**What:** The final stage emits `Plane`, not `Point` + `Vector`, because both Robot Components and visose/Robots accept `Plane` as the target frame natively. Speed is a `double` parallel tree.

**When:** At the consumer-facing boundary (Stage 6 output).

**Why:** Decouples MVP from any specific robot plugin (per STACK.md decision to defer the robot stack).

### Pattern 4: Demo-Curve Driven Smoke Test

**What:** Three GH definitions live alongside the script pack: `demo_straight.gh`, `demo_s_curve.gh`, `demo_closed.gh`. Each wires the entire pipeline end-to-end with hard-coded demo geometry. They are committed and run before any release.

**When:** Always. Replaces missing unit-test framework (see Testing below).

---

## Anti-Patterns to Avoid

### Anti-Pattern 1: The Mega-Script

**What:** A single C# Script component that takes the plan curve and spits out toolpaths.

**Why bad:** Violates the project's hard `one task = one component` rule. Hides intermediate state, makes debugging impossible, kills incremental development, and forces every change to recompile/re-paste the whole brick.

**Instead:** Always split. If a piece feels too small to be its own component, it is probably the right size — err on more, not fewer.

### Anti-Pattern 2: Custom IGH_Goo Wrappers in the MVP

**What:** Defining a custom `LivingFibersFin` class that bundles Brep + index + curvature + flat-pattern.

**Why bad:** Script components support custom types but lose preview, Bake, Member Index, and visual-inspection support. Defeats the inspectable-pipeline goal.

**Instead:** Stay on canonical GH types (`Brep`, `int`, `Plane`, `double`, parallel trees). Introduce custom Goo only in the compiled `.gha` phase if profiling shows tree-walking is a bottleneck.

### Anti-Pattern 3: Re-Indexing Downstream

**What:** Stage 2 assigns fin index 0..N. Stage 5 sorts fins by curvature and re-indexes them.

**Why bad:** Breaks the implicit contract that index 0 means the same fin everywhere in the graph.

**Instead:** Carry the original index as side-channel data; sort orderings are separate `int[]` outputs.

### Anti-Pattern 4: Forking Existing Scripts

**What:** Copying `surface_flatten_distortion_V1.cs` to `lf_fin_unroll_V1.cs` and editing in place.

**Why bad:** Fork drift. Bug fixes must be applied in two places, and `_V1` suffix loses meaning.

**Instead:** Adapter pattern (above). If `surface_flatten_distortion` truly needs new behavior, bump it to `_V2` in `55_C#_GH_Editor` and have LF point to V2.

### Anti-Pattern 5: Coupling to Robot Plugin Types in MVP

**What:** Stage 6 outputs `Movement` objects (Robot Components) or `Target` objects (visose Robots).

**Why bad:** Locks the project to one robot plugin choice prematurely. The robot phase is explicitly out of scope.

**Instead:** Output `(Plane, double)` parallel trees. The robot-phase add-on later wraps these into plugin-specific types.

---

## Testing Strategies

Grasshopper has **no canonical unit-test framework**. Approaches in declining order of cost-effectiveness for this project:

| Strategy | Cost | Coverage | Recommendation |
|----------|------|----------|----------------|
| **Golden-file demo `.gh` definitions** | Low | End-to-end | **PRIMARY.** Three definitions (`demo_straight.gh`, `demo_s_curve.gh`, `demo_closed.gh`) committed alongside the pack. Each is a smoke test. Bake known-good output to a reference `.3dm`; re-bake after changes and visual-diff in Rhino. |
| **Script-component header asserts** | Low | Per-component | Add a leaf component `lf_assert_count_V1` and `lf_assert_in_range_V1` that throws on mismatch. Sprinkle inside demo files at known-quantity boundaries (e.g., "after Stage 2 with count=13, assert 13 fins"). |
| **Reference-curve regression** | Medium | Numeric stability | For each demo curve, persist expected `Sum(m^2)`, `Min/Max curvature`, `Total polyline length` as JSON. A small `lf_regression_check_V1` reads JSON, compares within tolerance, lights up green/red. |
| **Visual diff via baked `.3dm`** | Medium | Geometric correctness | Bake demo output, diff against committed reference `.3dm` using Rhino's `_Compare` or just overlay in a viewport. Manual but reliable. |
| **xUnit on extracted libraries** | High | Pure-logic functions | Only worth it once compiled `.gha` exists. Extract pure functions (no Rhino doc dependency) into a separate `LivingFibers.Core` class library; test with xUnit + RhinoCommon NuGet. Defer until Phase F. |
| **CI in Rhino headless** (`Rhino.Inside.NUnit` style) | Very high | Full pipeline | Possible but heavy infra. **Out of scope** for a script-pack. |

**Rule:** every demo `.gh` is a regression test. If something used to render and now doesn't, the diff is the failure signal.

---

## Versioning Conventions

The project's existing `_V1`, `_V2` suffix on script filenames carries forward unchanged.

**Bump rules:**

| Change | Bump? | Example |
|--------|-------|---------|
| In/Out pin name added or removed | **Yes — `_V2`** | adding `Sum_m2` output -> `lf_flat_area_V2.cs` |
| In/Out pin **type** changed (e.g., `Curve` -> `Brep`) | **Yes — `_V2`** | breaks every downstream file |
| Internal logic change, same In/Out signature | **No** | bug fix, edit `_V1` in place |
| Default value changed in a way that changes output | **Yes — `_V2`** | otherwise existing definitions silently change behavior |
| New optional param appended at end | Borderline; prefer **`_V2`** | safer for "every step inspectable" rule |

**Both versions stay on disk** alongside each other. Old definitions referencing `_V1` keep working; new definitions use `_V2`.

The transition to compiled `.gha` retires the suffix in favor of NuGet-style semver on the assembly (`LivingFibers 0.4.0`). At that point each component has an internal `Exposure`/`Obsolete` attribute; old `_V1` script files stay on disk as legacy fallback for at least one release.

---

## File / Folder Layout

### MVP — Script-Pack Phase

```
58_Living_Fibers_GH_Plugin/
  .planning/                                  # GSD metadata (this file lives here)
  templates/                                  # canonical script library, mirrors 55_C#_GH_Editor convention
    lf_plan_curve_divide_V1.cs
    lf_wave_profile_eval_V1.cs
    lf_wave_lines_phased_V1.cs
    lf_profile_scale_V1.cs
    lf_loft_lamellas_V1.cs
    lf_fin_index_V1.cs
    ...
    lf_toolpath_pack_V1.cs
  projects/
    living-fibers/                            # exact duplicate of templates/, project-bound copy
      (same 22 .cs files)
      source_scripts_referenced.md            # adapter-to-source mapping table
  demos/
    demo_straight.gh
    demo_s_curve.gh
    demo_closed.gh
    reference_outputs/
      demo_straight_reference.3dm
      demo_straight_metrics.json
      ...
  user_objects/                               # what gets installed into Grasshopper UserObjects
    LivingFibers/                             # subfolder = panel grouping in the UI
      1_Form/
      2_Catalog/
      3_Unroll/
      4_Material/
      5_Curvature/
      6_Toolpath/
  README.md
  CLAUDE.md
  install.bat                                 # copies user_objects/LivingFibers/* to %APPDATA%/Grasshopper/UserObjects/
  .gitignore                                  # excludes bin/, obj/, *.gha, .3dmbak per project rule
```

### Compiled `.gha` Phase (Deferred)

Per STACK.md (lines 88-101) — `LivingFibers.csproj`, `Components/<Stage>/<Component>.cs`, `LivingFibersInfo.cs`, `manifest.yml`, `icon.png`. Each `Components/<Stage>/<Name>Component.cs` corresponds 1:1 to a `lf_*_V1.cs` script file from the MVP. The body of `SolveInstance` is the body of the script's `RunScript`, modulo I/O wiring through `DA.GetData` / `DA.SetData`.

---

## Reuse Map — Existing Scripts from `55_C#_GH_Editor`

Explicit binding between LF components and their source scripts. Tracks the adapter pattern.

| LF component | Wraps source script | Where in pipeline | Adapter changes |
|--------------|--------------------|--------------------|------------------|
| `lf_fin_unroll_V1` | `surface_flatten_distortion_V1` | Stage 3 | Rename inputs `S` -> `Fin`, outputs to `Flat`, `Distortion`, `Transform` |
| `lf_fin_uv_spine_unroll_V1` | `surface_uv_spine_flatten_V1` | Stage 3 (alt) | Rename only |
| `lf_fin_kink_split_V1` | `surface_kink_detect_V1` + `surface_flatten_kink_lines_V1` | Stage 3 | Compose two scripts in one wrapper; emit kink-curves as side-channel tree |
| `lf_source_curvature_sample_V1` | `surface_curvature_mesh_V4` | Stage 5 | Add UV-grid sampling; expose per-point scalar instead of mesh-only |
| `lf_curvature_heatmap_V1` | `surface_curvature_heatmap_V1` | Stage 5 | Rename only |
| `lf_toolpath_pattern_gen_V1` | `curve_dash_pattern_V2` | Stage 6 | Specialize to flat-pattern context; expose pattern-type enum |

Six of the 22 components are wrappers. The other 16 are new code. Notable new-code risk areas: `lf_curvature_to_flat_map_V1` (transport scalar through unroll transform), `lf_speed_from_curvature_V1` (calibration of mapping curve), and `lf_loft_lamellas_V1` (replicating the `felted pattern base.gh` form-language in script form).

---

## Scalability Considerations

| Concern | Plan-curve length | Fin count | Toolpath samples/fin | Total geometry budget |
|---------|------------------|-----------|----------------------|------------------------|
| **Studio prototype (one panel)** | <5 m | 13 | <500 | Trivial — recomputes <1s |
| **Full Felt-It-scale cave** | ~15 m perimeter, closed | 50-80 | 2000-5000 | Recompute 2-10s; `Data Dam` between Stage 1 and Stage 2 to avoid re-loft on Graph-Mapper drag |
| **Hypothetical large installation** | 30-50 m | 200+ | 10000+ | Compile to `.gha`; cache unroll results keyed on Brep hash; consider per-fin parallel `Parallel.ForEach` in Stage 3-5 |

**Key knob for responsiveness:** `Data Dam` components placed between Stage 2 (catalog) and Stage 3 (unroll), and between Stage 3 and Stage 5 (curvature). The expensive operations are unroll and curvature sampling; both should not re-fire on every Graph-Mapper twiddle in Stage 1.

---

## Sources

- [Rhino - Grasshopper Scripting: C#](https://developer.rhino3d.com/guides/scripting/scripting-gh-csharp/) (HIGH — official)
- [Rhino - Your First Component](https://developer.rhino3d.com/guides/grasshopper/your-first-component_legacy/) (HIGH — `GH_Component`, `Category`, `SubCategory`)
- [McNeel Discourse - Grasshopper plugin development conventions](https://discourse.mcneel.com/c/grasshopper-developer/) (MEDIUM — community)
- [mcneel/rhino-developer-samples (GitHub)](https://github.com/mcneel/rhino-developer-samples) (HIGH — McNeel canonical samples)
- [Long Nguyen - "Grasshopper Plug-in Development" tutorials](https://www.youtube.com/c/LongNguyenP) (MEDIUM — widely-cited community series on plugin structure and tab/category conventions)
- Project local: `D:\Projekte\SynologyDrive\55_C#_GH_Editor\projects\unroll-surfaces\` (HIGH — direct file inspection of reusable scripts)
- Project local: `D:\Projekte\SynologyDrive\55_C#_GH_Editor\CLAUDE.md` (HIGH — binding code conventions)
- `.planning/PROJECT.md` (HIGH — project requirements and modularity mandate)
- `.planning/research/STACK.md` (HIGH — runtime, build, and consumer-plugin constraints)
