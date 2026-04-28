# Pitfalls Research

**Domain:** Rhino 8 / Grasshopper C# Script-Pack + parametric architectural fabrication tooling for robotic dry-needle felting
**Researched:** 2026-04-28
**Confidence:** HIGH (GH/C# script component, unroll/loft, GH tree mechanics, Synology sync), MEDIUM (felting-specific calibration, IRB 6700-specific singularity behavior under specific toolpaths)

> Severity legend: **BLOCKER** = pipeline cannot ship, **ANNOYING** = wastes hours but recoverable, **COSMETIC** = quality-of-life.

---

## Critical Pitfalls

### Pitfall 1: Modern C# in script components silently breaks Rhino 7 fallback / forum copy-paste

**What goes wrong:**
A new script written in the Rhino 8 Roslyn editor uses `out var p`, switch-expressions, `record` types, target-typed `new()`, raw string literals, or umlauts in comments. It runs locally, but: (a) cannot be pasted into a legacy Rhino 7 C# component (CodeDom only supports up to ~C# 6), (b) breaks regex/diff tooling and forum quoting, (c) crashes on collaborator machines that opened the file in a slightly older Rhino 8 build (early 8.x had Roslyn version skew, see McNeel forum reports of "Method not found: ImmutableArray.AsSpan").

**Why it happens:**
Rhino 8 supports modern C# fully — there's no friction signal at write time. Devs default to the most ergonomic syntax.

**How to avoid:**
- Hard-enforce the `55_C#_GH_Editor` style guide: ASCII-only, no `out var`, no pattern matching, all outputs `ref object`, no string interpolation in geometry-critical paths.
- Add a pre-write checklist comment at the top of `grasshopper_csharp_learnings.md`: "If you didn't read this file, stop."
- Lint/grep step before saving: search for `out var`, `is X x`, `=> switch`, non-ASCII bytes.
- Prefer `string.Format` or simple concat over `$""` (also avoids ASCII risk if a path contains a German Umlaut).

**Warning signs:**
- IntelliSense suggests `out var` — you accept it.
- Collaborator says "your script doesn't compile here."
- Diff in git shows non-ASCII bytes (look for `\xC3\xA4` etc. in raw diff).

**Phase to address:** Phase 1 (foundation) — codify lint script + style-guide hard reference before any geometry code is written.
**Severity:** BLOCKER (collaborator handoff fails silently).

---

### Pitfall 2: `ref object` outputs assigned to a typed local that's never reassigned

**What goes wrong:**
Convention is all script-component outputs are `ref object A, ref object B, ...`. New scripts do `Curve A = curve; ` inside `RunScript` but forget to assign to the parameter `A` itself, or assign `A = somethingNull` early and overwrite later, leading to GH showing "null" downstream when the local actually holds a value.

**Why it happens:**
The `ref object` convention is unusual; muscle memory expects `return` semantics.

**How to avoid:**
- Last lines of every `RunScript` must be `A = ...; B = ...;` (assignment to the parameters themselves).
- Pattern: build all results into typed locals, only at the bottom box them: `A = (object)result;`.
- Wrap output assignment in a small helper region `// --- outputs ---` so it's visually obvious.

**Warning signs:**
GH component runs without error but downstream is null/empty. Hover output, see "no data."

**Phase to address:** Phase 1 (foundation) — bake into script template skeleton.
**Severity:** ANNOYING (catches every newcomer; eats 30-60 min before they spot it).

---

### Pitfall 3: DataTree path/branch confusion — graft / flatten / simplify chosen by guess

**What goes wrong:**
Per-fin per-point operations explode tree depth (e.g., 13 fins × 70 sample points × N curvature samples). User flattens to "make it work," loses fin grouping, and downstream toolpath gets concatenated across fins → robot tries to fly across the whole panel between fins.

**Why it happens:**
GH tree mechanics are not intuitive; flatten/graft are usually applied as black-box fixes.

**How to avoid:**
- **Document the path schema** for the whole pipeline up front: e.g., `{fin_index; sample_index}`. Every component states its expected input path and output path in a header comment.
- Prefer `DataTree<T>` explicitly in C# (`new DataTree<Point3d>()`, `tree.Add(p, new GH_Path(finIdx, sampleIdx))`) instead of returning `List<List<...>>` + relying on auto-grafting.
- Never `Flatten` in production — it's a debug tool. `Simplify` is OK but tag it.
- Add a "tree shape inspector" demo component as a debug aid.

**Warning signs:**
- A `Flatten` appears anywhere on the main pipeline.
- Toolpaths visualized in Rhino show one continuous polyline jumping between fins.
- Curvature values from one fin "bleed" into another's color heatmap.

**Phase to address:** Phase 2 (form generation) — set the path schema convention; Phase 3+ inherits it.
**Severity:** BLOCKER (wrong toolpath ordering = broken robot job, even if curvature math is right).

---

### Pitfall 4: Loft twists / corner artifacts on the wave-fin surfaces

**What goes wrong:**
Two phase-shifted wave polylines lofted to coffee-bean fin shapes produce a self-twisted surface. Seams mismatch where the polylines have different start points or opposing direction. Corner artifacts where the linear-array `Cull Pattern` produces alternating directions on consecutive fins.

**Why it happens:**
Grasshopper Loft does **not** auto-align section curves the way the Rhino `Loft` command does (confirmed in McNeel forum discussions). Linear-array + cull preserves curve domains but flips orientation depending on array index.

**How to avoid:**
- Always run input curves through `Flip Curve` with a consistent reference vector (e.g., the plan-curve tangent) before loft.
- Use the Loft `Options` "Align Sections" right-click setting **and** verify with a sample control polygon.
- For each fin: pick a canonical seam point (e.g., closest to plan-curve start) using `Curve.ClosestPoint` and `Curve.ChangeClosedCurveSeam` (closed curves) or reseed open curves to identical t=0.
- Build a "loft sanity check" component: returns `IsValid`, `IsTwisted` (heuristic: surface normal flips along V), and surface area — flag anomalies with `RuntimeMessage(GH_RuntimeMessageLevel.Warning, ...)`.

**Warning signs:**
- Fin surface looks fine in Top view, hourglass-shaped in Perspective.
- Unroll output is a bowtie shape.
- Surface area doubles the expected value (self-intersection).

**Phase to address:** Phase 2 (form generation) — must be solid before Phase 3 (unroll) consumes them.
**Severity:** BLOCKER (cascades into broken unroll, broken toolpath, broken everything).

---

### Pitfall 5: Unroll on non-developable surfaces — silent distortion vs crash

**What goes wrong:**
The "coffee-bean" wave-fin surfaces are **not** mathematically developable in general (any double curvature ruins it). `Unroll` either (a) succeeds with hidden distortion (stretches up to 30%+ depending on curvature), (b) crashes with "could not unroll, surface is not developable," or (c) returns a valid 2D shape that isn't actually a faithful flattening — felt cut to that pattern won't fit the 3D form.

**Why it happens:**
Grasshopper's `Unroll Surface` assumes developability. Doubly curved surfaces require `Squish`/`Smash` (approximation) or strip-decomposition. Per McNeel forum: "doubly curved surfaces aren't unrollable; cut into strips of developable surfaces."

**How to avoid:**
- **Use `surface_flatten_distortion_V1.cs`** (already exists in `55_C#_GH_Editor/projects/unroll-surfaces/`) with its distortion heatmap visible in Phase 3 output — this is precisely why it was written.
- Early sanity check: compute Gaussian curvature `K` at sample grid; if `|K|` exceeds a threshold (project-calibrated, start with `1e-4`), warn that "this fin is doubly curved — flat pattern is approximate."
- For fins with unavoidable double curvature: use `Squish` or strip-subdivide along V; chain into multiple sub-patterns.
- **Never** present an unrolled flat pattern as "ground truth" without showing the distortion map next to it.
- Build the geometry intentionally to be developable: ruled surfaces between two polylines (loft with degree=1 in V) are by construction developable. Higher-degree V loft introduces double curvature.

**Warning signs:**
- Unroll component fires a warning balloon (yellow triangle) — read it, don't ignore.
- Distortion heatmap shows red zones >5% (rough threshold for felt — wool stretches but localised >10% means cut piece won't lie flat).
- Sum of fin areas (3D) ≠ sum of unrolled areas (2D).
- Felt sample physically wrinkles when laid flat.

**Phase to address:** Phase 3 (unroll) — must surface distortion as a first-class output, not a hidden detail.
**Severity:** BLOCKER for fabrication accuracy; ANNOYING if you accept approximation up front.

---

### Pitfall 6: Curvature-on-flat-pattern mapping — the conceptual trap

**What goes wrong:**
"3D curvature mapped to 2D toolpath" sounds straightforward but breaks in three ways:
1. **Wrong curvature sampled.** Devs sample 2D curve curvature on the flat polyline instead of the original 3D surface curvature at the corresponding point — this gives near-zero values everywhere on a straight cut line, even if the 3D form is highly curved.
2. **Lost correspondence.** After unroll, the mapping from 2D point → 3D point is implicit. If the unroll is approximate, the closest-point lookup drifts; high-curvature 3D zones get assigned to wrong 2D regions.
3. **Direction matters.** Surface curvature is a tensor (principal curvatures + directions). Reducing it to a scalar via mean/Gaussian/max-abs throws away anisotropy — and felting along the principal-curvature direction may behave differently than across it.

**Why it happens:**
The hypothesis "high curvature → slow speed → denser felt → more stiff" is project-internal research, not validated. The pipeline is built before the validation experiment.

**How to avoid:**
- **Maintain explicit 3D↔2D point correspondence** as a first-class data structure throughout the pipeline. Don't recompute via closest-point; carry the mapping through `Surface.ClosestPoint` UV → store UV with each flat sample.
- Sample curvature in 3D (via `Surface.CurvatureAt(u,v)` → `SurfaceCurvature.Kappa(0)`, `Kappa(1)`, `Mean`, `Gaussian`) then transport the scalar to the 2D point via stored UV. Never compute curvature on the flat polyline as a substitute.
- Expose **all** scalar choices (mean, gaussian, max-|κ|, anisotropy) as alternative outputs so calibration can swap.
- Treat curvature→speed as **calibration parameter**, not law: build a Graph-Mapper-driven mapping `f(κ) → speed_normalized` so a felter can tune it after physical tests.
- Document in code that this hypothesis is **unvalidated** as of the project's current state — link to `PROJECT.md` Key Decisions row.

**Warning signs:**
- Heatmap on flat pattern looks "too uniform" or "all max" — likely sampling on the wrong geometry.
- Re-rolling the 2D pattern back onto 3D doesn't visually match the original.
- Felted prototype doesn't show the predicted stiffness gradient.

**Phase to address:** Phase 4 (curvature analysis) — get the mapping right; Phase 5 (toolpath) consumes it.
**Severity:** BLOCKER for project's core value proposition (curvature→speed pipeline must be sound).

---

### Pitfall 7: Graph-Mapper inputs use 0-1 normalised range — units are lost on the way out

**What goes wrong:**
Graph-Mapper outputs values in [0,1] (unless component is set otherwise). Devs feed it directly into `MoveZ` thinking "1.0 = 1 metre" — actually it means "1.0 of whatever scale you remap to, which you forgot to define." Heights end up as 1mm or 1km depending on ambient unit and previous remap.

Also: sampling density. Plan-curve divided into 70 steps but Graph-Mapper sampled at 10 — heights interpolate linearly between Graph-Mapper grid points, so high-frequency Graph-Mapper variations are aliased.

**Why it happens:**
Graph-Mapper UI shows a curve from (0,0) to (1,1) with no axis labels. Easy to forget the remap step.

**How to avoid:**
- Always pair Graph-Mapper with an explicit `Remap Numbers` (or C# `MathUtil.Remap`) and pass `target_min`, `target_max` as named component inputs.
- Set sampling density at least 2x the Graph-Mapper feature size (Nyquist). Default `Divide Curve` count ≥ 2× expected wave-frequency parameter.
- Document the unit convention in a comment block at top of every component reading Graph-Mapper outputs: `// Input g in [0,1]; remapped to mm via height_min/height_max`.

**Warning signs:**
Heights look flat / way too tall / inverted. Wave frequency on rendered fin doesn't match Graph-Mapper's visual frequency.

**Phase to address:** Phase 2 (form generation, parameter wiring).
**Severity:** ANNOYING (caught in first preview but ~1h debugging).

---

### Pitfall 8: Grasshopper file-size bloat from internalised geometry — kills Synology sync

**What goes wrong:**
Devs `Internalise data` on a Brep input to test a script standalone, then commit the .gh file. File grows from ~100 KB to ~80 MB. Synology Drive marks it dirty on every save, sync queues, conflicts arise on a second machine, `.3dmbak` autosaves of the host `.3dm` add another 60-300 MB. Repo is suddenly multi-GB.

**Why it happens:**
Internalising is a great debugging tool. No UI signal that the file size jumped.

**How to avoid:**
- Project rule: **never** commit `.gh` files with internalised geometry larger than ~500 KB.
- Maintain `.3dm` reference files for inputs (committed to repo if small, or kept out via `.gitignore`).
- The user's existing `.gitignore` already excludes `*.3dmbak`, `*.3dm`, `09_Medien/`, `08_Renderings/`, `07_3D_Druck/` — verify and extend with `*.gh.bak` and any large-output folders.
- Pre-commit check: warn if any `.gh` >1 MB.
- For sharable demos: separate `demos/` folder with deliberately-internalised .gh files, sized intentionally.

**Warning signs:**
- Synology Drive icon stuck on "syncing" for hours.
- Git status shows a huge .gh diff.
- `du -sh` on project shows unexpected GB.
- Conflict file appears: `Foo (Conflict from <Machine>) on YYYY-MM-DD.gh`.

**Phase to address:** Phase 1 (foundation) — establish convention before any .gh hits version control.
**Severity:** ANNOYING (project-wide; affects all collaborators).

---

### Pitfall 9: Junction `09_Medien` breaks on collaborator machines (Synology multi-Rechner)

**What goes wrong:**
User has `09_Medien` set up as a Windows junction to `E:\Medien\58_Living_Fibers_GH_Plugin\` (per project CLAUDE.md). Synology syncs the *folder entry* but on collaborator's machine `E:\Medien\…` doesn't exist → opening files in the project that reference media (icons, demo screenshots, plugin icon for Yak) → not found → silent breakage.

**Why it happens:**
Junctions are Windows reparse points, machine-local. Documented in project `CLAUDE.md` but easy to forget when adding plugin assets.

**How to avoid:**
- **Plugin-functional assets** (icon for `.gha`, manifest icon, demo `.gh` files referenced in tests) must live **outside** `09_Medien` — keep them in `00_Admin` or a new `assets/` folder under the code project root.
- `09_Medien` is for renders, photos, video; not for anything the build needs.
- Add a startup smoke test for collaborators: `dir 09_Medien` — if junction broken, print recovery command from project CLAUDE.md.

**Warning signs:**
Yak build fails with "icon.png not found." Demo .gh fails on collaborator's Rhino with referenced-image-not-found warnings.

**Phase to address:** Phase 1 (foundation, asset-folder convention) and Phase 6+ (Yak distribution).
**Severity:** ANNOYING (one collaborator stuck for an afternoon).

---

### Pitfall 10: Robot toolpath generation — wrist singularities at "natural" felt-orientation

**What goes wrong:**
The natural way to orient the felt-needle end-effector is "perpendicular to the felt surface, pointing into it." On large IRB 6700 models this means the tool Z aligns frequently with axes 4/6 → triggers wrist singularity. RAPID job either: (a) fails on download with "joint at singularity," (b) auto-avoids by sweeping wrist orientation, eating axis-5 limit on long toolpaths (per Autodesk Powermill report), (c) succeeds but with discontinuous wrist flip mid-stroke → tears the felt mat or damages the end-effector cable.

**Why it happens:**
Spherical-wrist 6-axis robots (IRB 6700 family) have a wrist singularity where axes 4 and 6 align. "Natural" tool orientations for surface-normal processes are exactly the configurations that align tool Z with axis 4. Documented in ABB IRB 6700 manuals and Autodesk Powermill forum threads.

**How to avoid:**
- Even though robot phase is **deferred**, Phase 5 toolpath output should already include a per-target **frame** (Plane: origin + tool-Z + tool-X), not just a polyline. Tool-X (the "approach direction" rotation around tool-Z) is a free parameter that lets the robot escape singularities — exposing it now means later you don't have to redesign the toolpath datastructure.
- Recommend a default tool-Z slightly tilted from surface normal (e.g., 10° toward feed direction) to break the alignment by construction.
- Output toolpath as `List<(Plane frame, double speed)>` per fin (already noted in STACK.md). Do NOT bake tool orientation into a "Z-up" assumption.
- Document workspace constraint: IRB 6700-150/3.20 has reach 3.2m; fins arranged on a panel >3m wide will need re-positioning or external axis. Flag panel-bounding-box check at Phase 5.

**Warning signs:**
- Toolpath frames have `Z = surface_normal` everywhere — singularity bait.
- Toolpath has any frame with `Plane.ZAxis ≈ ±plane_at_robot_base.ZAxis`.
- Robot Components / visose-Robots report `IK failed` or `singular configuration` on simulation.

**Phase to address:** Phase 5 (toolpath generation, MVP) — datastructure choice; deferred robot phase fully validates.
**Severity:** BLOCKER for deferred phase if datastructure is wrong; cheap to prevent now.

---

### Pitfall 11: Felting curvature→speed hypothesis is unvalidated — calibration risk

**What goes wrong:**
Project ships a tool that produces toolpaths with modulated speed based on curvature. First physical test reveals: (a) the relationship between needle dwell-time and felt density is non-linear / non-monotonic with the assumed curvature scalar, (b) wool fibre orientation and humidity matter more than curvature, (c) the threshold for "perceptibly stiffer" felt is a small band — outside it, all speeds look identical in the final piece. Tool is technically correct but produces panels that don't behave as predicted.

**Why it happens:**
The premise is research, explicitly flagged in `PROJECT.md` Key Decisions: "Krümmung→Geschwindigkeit-Mapping als Hypothese ... validiert sich erst durch Filzen."

**How to avoid:**
- Build the speed-mapping as a **Graph-Mapper-driven function**, not a hard-coded `speed = base / κ` formula. Calibration is a project deliverable, not a constant.
- Phase 5 (toolpath) must output **both** the modulated polyline **and** a baseline constant-speed polyline so physical tests can compare like-for-like.
- Reserve a "calibration sample" deliverable: rectangular felt swatch with a deterministic speed gradient (linear ramp), so the felter can build a κ↔stiffness lookup table empirically.
- Document explicitly in user-facing docs: "Speed values are nominal; calibrate against your felt batch and needle setup."

**Warning signs:**
- All produced panels feel "the same" or unexpected in stiffness distribution.
- Felter says "we always run at one speed anyway, the modulation isn't perceptible."
- Physical curvature radius of finished panel deviates >20% from CAD.

**Phase to address:** Phase 5 (toolpath) — design for tunability; Phase 7+ (physical validation, post-MVP).
**Severity:** ANNOYING for tool ship; BLOCKER for project's research thesis (but explicitly accepted up-front).

---

### Pitfall 12: "Works on my machine" — version drift across studio team

**What goes wrong:**
Leo develops on Rhino 8.20+ with Roslyn editor. Brooklyn / Elias / Nikolaos / Nisanth on different Rhino 8 builds (8.0–8.15) have older Roslyn, hit `Method not found: ImmutableArray.AsSpan` errors, can't open the demo .gh files. Different .NET 8.x patch levels also matter for some BCL APIs.

**Why it happens:**
Rhino 8 self-updates aren't synchronised across team members; minor versions had observable Roslyn skew.

**How to avoid:**
- Pin a **minimum Rhino version** in the project README — start with `8.20`, raise only with team consensus.
- Require team members to update before working on plugin code; document the `Help → Check for Updates` step.
- Avoid bleeding-edge .NET BCL APIs in the script-pack phase (stick to .NET 7 surface).
- Demo `.gh` files saved with explicit "Save with components compatible with older Grasshopper" if available.
- Maintain a `MACHINE_SETUP.md` in project root that includes Rhino version, .NET runtime, Yak version, junction-recreation command — collaborators run through it once.

**Warning signs:**
"It crashes when I open the file" without a stack trace. Discord/Slack pings about errors that Leo can't reproduce.

**Phase to address:** Phase 1 (foundation) — version-pin doc; revisit at every milestone.
**Severity:** ANNOYING (recurring; eats meeting time).

---

### Pitfall 13: Yak distribution missteps (deferred phase but design-impacting)

**What goes wrong:**
At Yak push time: (a) `manifest.yml` lists wrong target Rhino version → package installs but doesn't load, (b) icon path in `manifest.yml` references `09_Medien` (junction-broken on push machine) → no icon, (c) `.gha` references RhinoCommon by version `8.20.*` but uploaded as `rh8_0-any` → load fails on Rhino 8.0–8.19 users, (d) GPL-3.0 robot-plugin dependency leaks into a closed plugin distribution.

**Why it happens:**
Yak metadata is easy to fill wrong; failures are runtime, not build-time.

**How to avoid:**
- Plugin assets (icon, manifest) live in code-project root, **never** in `09_Medien`.
- `manifest.yml` reviewed against `developer.rhino3d.com` template at build time.
- Yak build run on a clean machine in CI (Paramdigma/setup-yak GitHub Action) before any public push.
- Decision early: if Robot Components (GPL-3.0) is ever a hard dependency, the plugin must also be GPL-3.0 or kept proprietary-by-not-depending — defer linking choice to deferred phase, but document it.
- Test-install the `.yak` from a local file via `_PackageManager` before pushing public.

**Warning signs:**
Plugin shows in `_PackageManager` but icon is missing / components don't load / `Yak.exe push` succeeds but downloaders complain.

**Phase to address:** Phase 6+ (Yak distribution, deferred) — flag now in roadmap.
**Severity:** ANNOYING (cosmetic-to-broken depending on which symptom hits).

---

## Technical Debt Patterns

| Shortcut | Immediate Benefit | Long-term Cost | When Acceptable |
|----------|-------------------|----------------|-----------------|
| Internalise geometry into .gh for "self-contained demo" | One-click reproducibility for Leo | File bloat, sync conflicts, unreviewable diffs | Demo-only files in `demos/`, never on main pipeline .gh |
| `Flatten` to "fix" tree-mismatch errors | Pipeline runs immediately | Per-fin grouping lost; toolpaths concatenated wrong | Never on main pipeline; OK in throwaway debug branches |
| Hardcode wave-frequency / amplitude constants in script | Skip plumbing parameters out | Re-edit every script for new design; loses GH live-tuning advantage | Only in dev sandbox scripts pre-Phase-2 |
| Use `Squish` everywhere instead of solving developability | Always produces a flat pattern | Hidden distortion, felt won't fit, calibration drift | Once distortion is surfaced as visible output and < threshold |
| Sample curvature on flat 2D polyline (cheap) | Skips 3D↔2D mapping plumbing | Wrong curvature values, broken core thesis | Never |
| Skip ASCII / `ref object` / no-`out var` style | Faster typing | Breaks collaborator handoff and Rhino 7 fallback | Never (project rule) |
| Bake toolpath as polyline-only (no per-target frame) | Simpler datastructure | Robot phase requires re-design; singularity-avoidance impossible | Never — design the frame in from MVP |
| Assume IRB 6700 will "just work" without DH-param verification | Defer integration | Discover at fab-time that custom-model XML is needed | Acceptable now (deferred phase) — flag for Phase 6 |

---

## Integration Gotchas

| Integration | Common Mistake | Correct Approach |
|-------------|----------------|------------------|
| Rhino 8 C# Script Component | Using `out var`, pattern matching, records | Stick to project style guide; ASCII / `ref object` / pre-declared locals |
| `surface_flatten_distortion_V1.cs` reuse | Copy script body into a new file, re-author from scratch | Drop existing file in unchanged; per `55_C#_GH_Editor` convention store in both `templates/` and `projects/living-fibers/` |
| Graph-Mapper | Read output as if it were already in target units | Always pair with explicit `Remap Numbers` step + named min/max inputs |
| DataTree across components | Output `List<List<T>>`, rely on auto-graft | Build `DataTree<T>` explicitly with deterministic `GH_Path` schema |
| Loft section curves | Pass arrays of curves with mismatched seams/directions | `Flip Curve` against reference; align seams; enable Loft "Align Sections" |
| Synology Drive sync | Save .gh file with internalised Brep > 5 MB | Keep heavy data in adjacent `.3dm`; reference, don't internalise |
| Yak package | Manifest icon path under `09_Medien` | Icon next to `.csproj`, committed to git, machine-independent |
| Robot Components / visose Robots (deferred) | Pass polylines without orientation | Output `List<(Plane, speed)>` from Phase 5; orientation is a first-class output |
| Multi-machine team | Different Rhino 8 minor versions | Pin minimum Rhino version in README; document update step |

---

## Performance Traps

| Trap | Symptoms | Prevention | When It Breaks |
|------|----------|------------|----------------|
| Curvature sampling on `Mesh` from `Surface` via `Mesh.Faces` iteration | GH lag on solver, Rhino UI freezes ≥1s on slider drag | Sample directly via `Surface.CurvatureAt(u,v)` on UV grid, only mesh for visualization | Fin count × samples > ~50 000 |
| `RebuildSurface` / `Brep.CreateFromLoft` invoked per slider tick on full data tree | Slider feels "sticky," 5-10 fps interaction | Cache last-good loft in `RunScript` static field keyed on input hash; recompute only on key change | Fin count > 20 |
| `Curve.ClosestPoint` for 3D↔2D correspondence inside per-sample loop | O(n²) cost on dense grids; visibly slow at fin-count×sample-count > 1k | Precompute UV at sample time; carry through pipeline as data | Sample density > 50 per fin |
| Internalised geometry on high-frequency-edited .gh | File bloat (see Pitfall 8) + slow autosave / sync | Don't internalise large data on production .gh | File >5 MB |
| `Mesh.Append` in loop | O(n²) on big meshes | Use `Mesh.CreateFromMeshes` / `Mesh.Append(IEnumerable<Mesh>)` batch overload | Total face count > 100k |

---

## Security Mistakes

Domain has minimal traditional security surface (no network, no auth, no PII). Domain-specific issues:

| Mistake | Risk | Prevention |
|---------|------|------------|
| Distributing `.gha` with embedded paths to local filesystem | User's machine paths leak in stack traces / logs | Use `Rhino.RhinoDoc.ActiveDoc.Path` + relative resolution, never hardcode `D:\Projekte\…` |
| Robot RAPID code generated with absolute base-frame coordinates committed to git | Reveals shop floor layout / robot identity (low risk but unprofessional) | Generate RAPID at fab-time; `.gitignore` `.mod` / `.prg` outputs |
| Plugin loads arbitrary user-supplied `.cs` at runtime | Code injection (low — Rhino is trusted environment, but worth flagging if added later) | If runtime script-loading is added in deferred phase, sandbox via Roslyn restricted compilation |
| GPL-3.0 robot dependency in a closed-source plugin | License violation | Decide license up front (Phase 6); if linking GPL → plugin is GPL |

---

## UX Pitfalls

| Pitfall | User Impact | Better Approach |
|---------|-------------|-----------------|
| Single mega-component does form-gen + unroll + curvature + toolpath | Black box; can't inspect intermediate steps; hard to debug bad fin | Project rule already enforces: one component = one task; every step has visible In/Out pins |
| Distortion / curvature shown as numbers only | User can't tell if pattern is "good enough" at a glance | Heatmap visualization on flat pattern alongside numeric outputs (existing scripts already do this — keep) |
| No demo / starter `.gh` files | New collaborator opens repo, sees `.cs` files, doesn't know how to wire them | Provide three demo .gh files matching `PROJECT.md` requirements: straight-line, S-curve, closed half-circle |
| Toolpath previewed only as flat polylines | Felter can't preview where high/low speed zones are | Color-code toolpath by speed (using `Display Pipeline` or polyline segment colors); export legend |
| Errors as silent zero-output | Pipeline runs, output is empty, downstream confused | Emit `RuntimeMessage(level, "human-readable reason")` in every component; never silently fail |
| Graph-Mapper without unit hint | User adjusts curve, sees no change or absurd change | Components reading Graph-Mapper output show min/max remap range as a passive output for sanity |

---

## "Looks Done But Isn't" Checklist

- [ ] **Wave-fin loft:** verify no twist on **all three demo curves** (straight, S, closed) — not just the easy one
- [ ] **Unroll:** verify distortion heatmap is visible AND its max value is logged AND > threshold cases emit a warning balloon
- [ ] **Curvature analysis:** verify 3D↔2D point correspondence by re-rolling a sample — should map back within <5% positional error
- [ ] **Toolpath frame:** verify per-target `Plane` includes a non-trivial tool-X (not just default world-X) — singularity bait if all frames are `XYPlane`-aligned
- [ ] **Speed modulation:** verify a constant-speed baseline output exists alongside modulated, for A/B physical tests
- [ ] **Graph-Mapper:** verify all three (height, frequency, amplitude) Graph-Mappers have explicit Remap-Numbers downstream with named min/max inputs
- [ ] **Tree shape:** every pipeline stage's path schema documented in component header; no `Flatten` in production wires
- [ ] **`.gh` files:** no internalised geometry > 500 KB on main pipeline; demo files clearly tagged
- [ ] **Style guide:** grep run for `out var`, `is X x`, `=> switch`, non-ASCII bytes — clean
- [ ] **Asset paths:** plugin icon, manifest, demo .gh's all under code-project root (not under `09_Medien`)
- [ ] **Rhino version pin:** README states minimum Rhino 8 version; collaborators on team confirmed updated
- [ ] **Junction `09_Medien`:** smoke-test command in MACHINE_SETUP.md; recovery command documented
- [ ] **Reused `55_C#_GH_Editor` scripts:** dropped in unchanged; not re-implemented from scratch
- [ ] **Output datatypes:** toolpath = `List<(Plane, speed)>` per fin (or equivalent DataTree shape) — not bare polyline
- [ ] **Felter calibration:** documented that speed values are nominal; calibration sample swatch deliverable scoped

---

## Recovery Strategies

| Pitfall | Recovery Cost | Recovery Steps |
|---------|---------------|----------------|
| Modern C# leaked in (Pitfall 1) | LOW | grep + sed pass; re-paste from clean template; commit fix |
| `ref object` not assigned (Pitfall 2) | LOW | Add `A = result;` at end of `RunScript`; re-solve |
| Tree path confusion downstream (Pitfall 3) | MEDIUM | Refactor offending component to emit explicit `DataTree<T>`; cascade fix to consumers |
| Twisted loft (Pitfall 4) | MEDIUM | Add `Flip Curve` + seam-alignment upstream; re-loft; verify with sanity-check component |
| Non-developable unroll distortion (Pitfall 5) | HIGH | Either (a) accept and surface distortion, (b) redesign fin to be ruled (loft degree 1 in V), (c) strip-subdivide. (b) is cheapest if caught in Phase 2 |
| Wrong curvature sampling (Pitfall 6) | MEDIUM-HIGH | Refactor to carry UV through pipeline; resample on Surface, not on flat polyline; re-validate with re-roll test |
| Graph-Mapper unit confusion (Pitfall 7) | LOW | Add `Remap Numbers`; document min/max |
| Internalised .gh bloat (Pitfall 8) | MEDIUM | `git filter-repo` to purge from history (or accept and re-init repo if before public push); add pre-commit size check |
| Junction broken on collaborator (Pitfall 9) | LOW | Recreate junction with `mklink /J` per project CLAUDE.md; move plugin assets out of `09_Medien` |
| Robot singularity at fab-time (Pitfall 10) | HIGH | Re-author Phase 5 to expose tool-X frame parameter; offset surface-normal default by ~10°; re-simulate |
| Calibration mismatch (Pitfall 11) | HIGH (research, not engineering) | Calibration sample swatch → empirical κ↔stiffness LUT → wire as Graph-Mapper input; ship tool with calibration step documented |
| Version drift across team (Pitfall 12) | LOW | Pin Rhino version; collaborators update; document in MACHINE_SETUP.md |
| Yak metadata wrong (Pitfall 13) | LOW | Fix `manifest.yml`, bump patch version, re-push |

---

## Pitfall-to-Phase Mapping

| Pitfall | Prevention Phase | Verification |
|---------|------------------|--------------|
| #1 Modern C# style drift | Phase 1 (foundation) | Lint script in CI / pre-commit; clean grep output |
| #2 `ref object` unassigned | Phase 1 (template skeleton) | Smoke test: every script outputs non-null on demo input |
| #3 Tree path confusion | Phase 2 (form gen) — schema set; inherited by 3-5 | Path schema documented in every component header; no `Flatten` on main wires |
| #4 Loft twist / seam | Phase 2 (form gen) | Sanity-check component flags twisted/invalid fins; all 3 demo curves pass |
| #5 Non-developable unroll | Phase 3 (unroll) | Distortion heatmap visible; max distortion logged; warning balloon on > threshold |
| #6 Curvature sampling on wrong geom | Phase 4 (curvature) | Re-roll test: 2D→3D maps back within 5% positional error |
| #7 Graph-Mapper unit confusion | Phase 2 (parameter wiring) | Every Graph-Mapper paired with named-min/max Remap |
| #8 .gh internalised-data bloat | Phase 1 (foundation) — convention; ongoing | Pre-commit: warn on `.gh` >1 MB |
| #9 Junction broken | Phase 1 (asset folder convention) | Plugin-functional assets outside `09_Medien`; smoke-test in MACHINE_SETUP.md |
| #10 Robot singularity | Phase 5 (toolpath datastructure) — prevent; Phase 6+ (deferred) — validate | Frame output non-trivial; default tool-Z offset documented |
| #11 Felting calibration | Phase 5 (toolpath, tunable mapping); Phase 7+ (physical) | Constant-speed baseline shipped alongside modulated; calibration swatch deliverable |
| #12 Team version drift | Phase 1 (README / MACHINE_SETUP); ongoing | Min-Rhino-version pinned; collaborators on same minor |
| #13 Yak distribution | Phase 6+ (deferred Yak) | Test-install from local `.yak` before public push; CI build via Paramdigma/setup-yak |

---

## Sources

- McNeel forum: [Rhino 8 C# Script component multiple problems](https://discourse.mcneel.com/t/rhino-8-c-script-component-multiple-problems/168585)
- McNeel forum: [Twisted Lofts From Varying Curve Start Points](https://discourse.mcneel.com/t/twisted-lofts-from-varying-curve-start-points/191219)
- McNeel forum: [SOLVED: aligning flipped loft control curves](https://www.grasshopper3d.com/forum/topics/invalid-loft)
- McNeel forum: [Unroll doubly curved surface](https://discourse.mcneel.com/t/unroll-doubly-curved-surface/60884)
- McNeel forum: [UnrollSrf Vs Squish on developable surfaces](https://discourse.mcneel.com/t/unrollsrf-vs-squish-on-developable-surfaces/201931)
- McNeel forum: [Reroll a 2d Pattern back onto a 3d Developable surface](https://discourse.mcneel.com/t/reroll-a-2d-pattern-back-onto-a-3d-developable-surface/79119)
- Autodesk Powermill forum: [Wrist singularity issues for ABB robot config](https://forums.autodesk.com/t5/powermill-forum/wrist-singularity-issues-for-abb-robot-config/td-p/9607226)
- ABB Robotics forum: [Singularity discussion](https://forums.robotstudio.com/discussion/7908/singularity)
- ABB IRB 6700 product specification (3HAC044265-001)
- arXiv: [Path Planning and Optimization for Cuspidal 6R Manipulators](https://arxiv.org/html/2501.18505)
- McNeel official: [Grasshopper Scripting: C#](https://developer.rhino3d.com/guides/scripting/scripting-gh-csharp/)
- Project documents: `D:\Projekte\SynologyDrive\58_Living_Fibers_GH_Plugin\.planning\PROJECT.md`, `STACK.md`
- Project conventions: `D:\Projekte\SynologyDrive\55_C#_GH_Editor\CLAUDE.md`, `grasshopper_csharp_learnings.md` (referenced)
- Project root: `D:\Projekte\SynologyDrive\CLAUDE.md` (Synology / junction conventions)

---
*Pitfalls research for: Rhino 8 / GH C# script-pack + parametric fabrication tooling for robotic dry-needle felting*
*Researched: 2026-04-28*
