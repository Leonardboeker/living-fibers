# Feature Landscape

**Domain:** Grasshopper plugin for parametric architectural fabrication — fin-lamellae form generation + surface unroll + curvature-modulated felting toolpaths
**Researched:** 2026-04-28
**Confidence:** HIGH for table-stakes patterns (well-established GH/fabrication conventions), MEDIUM for differentiator framing (the curvature→needle-felting-speed mapping is novel research, no public prior art to compare), HIGH for anti-features (Project's Out-of-Scope list is explicit)

---

## Summary

This plugin sits at the intersection of three established Grasshopper niches:

1. **Parametric form generation** (variation along curve, sine/wave drivers, Graph-Mapper UX)
2. **Surface unroll / flatten + fabrication patterning** (FabTools, Bowerbird, Ivy, Crane, Open Nest, native `Unroll`)
3. **Toolpath generation** (Caterpillar, Bark Beetle, KUKA|prc, Robot Components, visose/Robots)

Users in this niche have strong expectations from those neighbors. Missing table-stakes features (numbered fin output, flat-pattern previews, m² readout, baking groups, decent component icons/help) makes the tool feel amateur and gets it abandoned at studio crit. The **differentiator is narrow and specific**: a per-point 3D-curvature → felting-needle-speed scalar attached to flat-pattern toolpaths, exported as a clean `(Plane, speed)` datatype that any downstream robot plugin can consume. Everything else is plumbing — important plumbing, but plumbing.

The **anti-features list is unusually load-bearing here** because the project sits inside a research studio (Living Fibers, IAAC) where Term-3 deadlines tempt scope into "ship the Felt-It cave." `PROJECT.md` is explicit: the tool is generic, the cave is one application. Honor that.

---

## Table Stakes

Features users expect. Missing = product feels incomplete or unprofessional, definition gets abandoned.

### Form Generation

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Single Plan-Curve input (open / curved / closed) | This is the project's core promise — `PROJECT.md` Active req #1 | Low | Accept `Curve`, internally `ToNurbsCurve()`; no Brep / Surface input branching in MVP |
| Curve.DivideByCount with exposed Count param | Universal GH pattern, every form-from-curve workflow has this | Low | Default 70 (matches `felted pattern base.gh`) |
| Sine driver via Graph-Mapper input | User's existing convention; familiar to GH users; no new UI to learn | Low | Accept Graph-Mapper output as `0..1` re-mapped values |
| Two phase-shifted wave-line sets | Direct port from `felted pattern base.gh` — coffee-bean profile depends on it | Low | Phase shift as exposed param (default π) |
| Loft-to-coffee-bean profile | Required for the Felt-It-style fin shape | Medium | Loft options pin (Normal / Tight / Loose) — expose, don't hardcode |
| Z-height parameter | `PROJECT.md` Active req #3 | Low | Single number input; if Graph-Mapper modulates, modulation overrides |
| Amplitude/depth ("how far does it stick out") parameter | `PROJECT.md` Active req #3 | Low | Same pattern as Z |
| Variation along curve via Graph-Mapper for height / freq / amplitude per t | `PROJECT.md` Active req #4 | Medium | Three separate Graph-Mapper inputs; document which maps to which |
| Demo Plan-Curves work end-to-end (line, S-curve, semicircle/closed) | `PROJECT.md` Active req #9 — non-negotiable smoke test | Medium | Ship example .gh files, one per curve type |

### Fin Catalog & Inspection

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Numbered list of individual fin surfaces | `PROJECT.md` Active req #5; required for unroll → cut → label workflow | Low | Output `DataTree<Surface>` with index path, plus separate `List<int>` of IDs |
| Fin-by-fin preview (one-component-per-fin baking) | Modularity convention (`PROJECT.md` line 67) | Low | Each fin a separate output branch so downstream `Item` index components work |
| Per-fin centroid + label TextDot output | Fabrication baseline: parts must be labelable on the cut sheet | Low | Match label format to flat-pattern label (same ID both places) |

### Surface Flatten / Unroll

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Per-fin unroll to flat 2D pattern | `PROJECT.md` Active req #6; reuse `surface_flatten_distortion_V1` | Medium | Already written — drop in |
| Distortion preview (color-coded heatmap on flat pattern) | Standard in FabTools/Crane/Bowerbird; absence makes user distrust the unroll | Medium | Reuse from existing script; expose threshold |
| Kink detection on flat pattern | Reuse `surface_kink_detect_V1` + `surface_flatten_kink_lines_V1` | Medium | Output kink polylines on flat pattern; user decides cut/fold |
| Per-fin label TextDot on flat pattern (matches 3D label) | Without this, you cannot reassemble after cutting — fabrication-killer | Low | Same numeric ID as 3D fin |
| Bake to dedicated layer with group | Standard GH best practice; users expect "Bake → Layer:Fins_Flat" | Low | Component-level `BakeGeometry` override |

### Curvature Analysis

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Per-point 3D-curvature value on each fin | `PROJECT.md` Active req #7 — drives the toolpath modulation | Medium | Reuse `surface_curvature_heatmap`, `surface_curvature_mesh_V1..V4` |
| Mean / Gauss / Principal curvature outputs (separately) | All four are standard; users want to choose | Medium | Already in existing scripts; expose all, don't pre-pick |
| Heatmap mesh output for visual debugging | Without it, scalar values are abstract; user cannot eyeball "where is it slow?" | Low | Reuse existing |
| Curvature values transferred from 3D surface to flat-pattern points | The whole point — modulation happens on flat, but curvature is from 3D | Medium-High | Critical: UV-mapped lookup. Reuse `surface_uv_spine_flatten_V1` lookup pattern. |
| Threshold/clamp parameter for curvature | Outliers blow out the heatmap and the speed mapping; users always want a clamp | Low | Min/Max numeric inputs; default `0..auto` |

### Toolpath Generation

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Toolpath polylines on flat pattern | `PROJECT.md` Active req #8 — core deliverable | Medium | At minimum: contour offsets + parallel zigzag. Both common. |
| Path pattern selector: contour / zigzag / spiral | Industry standard (Caterpillar, Bark Beetle, slicers) | Medium | Three components, not one with mode-switch — modularity convention |
| Path density (line spacing) parameter | Universal; without it, output is one fixed density | Low | mm input |
| Per-vertex `(Point, Plane, scalar)` output | Required for downstream robot plugins; both Robot Components and visose/Robots accept this | Low | Plane = `Plane.WorldXY` translated, normal aligned to flat-pattern surface normal (Z+ in flat = needle direction) |
| Dash-pattern on toolpath | Reuse `curve_dash_pattern_V1..V2` | Low | Drop-in |

### Material Quantification

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Total m² of felt across all fins | `PROJECT.md` Active req #6 (m² Filz gesamt) | Low | Sum of `AreaMassProperties.Compute(flat_pattern).Area` |
| m² grouped per bahnbreite (roll width) | `PROJECT.md` Active req #6 | Medium | Inputs: list of available roll widths (mm); per-fin assigned to smallest fitting width |
| Per-fin bbox dimensions | Studio-print-shop expects this on the cut list | Low | Width × Height of OBB on flat pattern |

### UX / Component Hygiene

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| Clear component naming (parameter type in name, e.g. "Plan Curve" not "Curve") | GH best practice; users dislike generic names | Low | Apply to script-pack labels too — set `(x)`, `(y)` etc. |
| Tab grouping ("LivingFibers" or split: "LivingFibers / Form", "/ Unroll", "/ Toolpath") | Standard plugin UX; without it components scatter into "Script" tab | Low | For MVP, prefix component nicknames |
| Help text on every component (description + tooltip) | Without help text, no one figures it out 6 months later | Low | Set `Component.Description`; in script pack: leading `// summary:` block |
| Preview baking with group + dedicated layer | Standard expectation; without it, baked output is loose chaos | Low | Custom `BakeGeometry` + `Group` |
| Sensible default values | Without them, dragging the component onto canvas does nothing visible — instant abandonment | Low | Match `felted pattern base.gh` defaults (Count 70, freq B≈31, etc.) |
| Icons for each component (in `.gha` phase) | Mandatory for shipped plugins; no icon = "looks broken" | Medium | Deferred to compile phase |

---

## Differentiators

Features that set this product apart. Not expected, but valued. The first one is **the** competitive moat.

| Feature | Value Proposition | Complexity | Notes |
|---------|-------------------|------------|-------|
| **Curvature → felting-speed scalar mapping** | The unique research angle. High 3D-curvature → slow needling → denser felt → structural stiffening. No other plugin in the GH/fabrication space maps surface differential geometry to needle-process speed for dry-needle felting. This is the IAAC research thesis. | Medium | `PROJECT.md` Active req #8 + Key Decision row 5. Output: `(Plane, speed_mm_per_s)`. Curvature is sampled from 3D surface, looked up via UV at each flat-pattern toolpath vertex. Expose mapping function (linear / inverse / clamped) as parameter. |
| **Curvature lookup from 3D → flat 2D toolpath via UV-spine** | Hard problem most flatten tools punt on. Users get curvature on 3D, separately get flat toolpath, manually try to correlate. Solving this end-to-end is differentiation. | High | Reuse `surface_uv_spine_flatten_V1`; needs careful UV correspondence on developable + near-developable surfaces |
| **Generic Plan-Curve input — works for raumteiler, S-wall, höhle** | Most studio-research GH definitions are bespoke to one geometry. This one is generic by contract. | Low (as project discipline) | Anti-feature flip-side: actively refuse to bake in Felt-It-cave geometry |
| **Modular component-per-task architecture** | Standard GH plugins ship monolithic "do-everything" components (KUKA\|prc historically; some Robot Components mega-components). Atomic components per `PROJECT.md` line 67 means every intermediate is inspectable. | Low (architectural) | Cost: 15–25 components instead of 5. Worth it for debugging. |
| **Robot-plugin-agnostic output datatype** `(Plane, speed)` | Both Robot Components and visose/Robots accept this. Locking to neither preserves optionality. | Low | Output as paired `List<Plane>` + `List<double>` (no custom struct). Downstream user wires into `Target` or `Movement` themselves. |
| **Roll-width-aware nesting hint output** | Nice-to-have but most flatten plugins skip it. Output: per-fin, "fits in roll width X mm" + total m² per roll group. | Medium | Greedy bin-pack by width; not full 2D nesting (deliberate — see anti-features) |
| **Felting-specific dash-pattern toolpath** | Continuous needle path is wrong for felting (needle dwells); dashed pattern matches actual machine kinematics. Reuse `curve_dash_pattern_V1`. | Low | Differentiates from generic CNC/3DP toolpath plugins which assume continuous extrusion |

---

## Anti-Features

Features to **explicitly NOT build**. The project is in a studio with deadline pressure; these temptations are real.

| Anti-Feature | Why Avoid | What to Do Instead |
|--------------|-----------|--------------------|
| **RAPID / robot-program export (ABB, KUKA, UR)** | `PROJECT.md` Out of Scope #1; Term-3 scope explicitly trims to toolpath generation. Building this absorbs weeks. | Output `(Plane, speed)` lists. Let user wire into Robot Components / visose/Robots themselves. |
| **Full 2D nesting / sheet-layout optimizer** | Open Nest exists, RhinoNest exists. Reinventing it = 2 weeks lost. | Output flat patterns + bbox + roll-width hint. Let user pipe into Open Nest. |
| **Custom Felt-It-cave geometry baked in** | `PROJECT.md` Out of Scope #5: "Tool muss generisch sein, nicht auf Term-3-Display-Form festgelegt". Tempting because the deadline output IS a cave. | Generic Plan-Curve input. Ship the cave as one of three demo `.gh` files alongside line + S-curve. |
| **UR-robot output / kinematics** | `PROJECT.md` Out of Scope #4: workspace too small. | Don't add UR examples. Document ABB IRB 6700 as the reference. |
| **Mobile / web UI** | `PROJECT.md` Out of Scope #3. Pure GH tool. | n/a |
| **Synthetic / hybrid material logic** (binder ratios, composite sims) | `PROJECT.md` Out of Scope #2: pure catalan wool. | Single material: felt. Roll widths configurable, but no material model. |
| **Form-finding / physics simulation (Kangaroo-style relaxation)** | Out of scope for the form-generation phase; the form is parametric (sine + Graph-Mapper), not relaxed. Would expand scope by a milestone. | Defer to a later phase or external Kangaroo definition. |
| **Live preview during slider drag** of curvature heatmap on 100+ fins | Performance trap. GH redraw of 100 colored meshes during slider drag = 5+ second lag. Users blame the plugin. | Compute heatmap only on demand (boolean toggle input "Show Heatmap"); off by default after first solve. |
| **Auto-save / project-file integration** | Not GH-conventional; bloat. | Rely on `.gh` document. |
| **One mega-component "GenerateEverything"** | Violates `PROJECT.md` modularity convention (line 67). | Atomic components — explicit project rule. |
| **Mode flags inside one component** ("path_type: 0=contour, 1=zigzag, 2=spiral") | Hides behavior; harder to debug. Three components is clearer. | Three separate components: `LF_Path_Contour`, `LF_Path_Zigzag`, `LF_Path_Spiral`. |
| **Custom toolpath strategies for non-felting processes** (laser, milling, FDM) | Scope creep — those have their own plugins (Caterpillar, Bark Beetle). | Stay focused on dry-needle felting kinematics (dashed, needle-direction-aware). |
| **Curvature from non-developable surfaces with auto-cut-into-developable-strips** | Big problem in industry (Crane, Pneuma); not the project's problem. Fins are near-developable lofts. | Detect kinks, output kink lines, let user split manually if needed. Reuse `surface_kink_detect_V1`. |

---

## Feature Dependencies

```
Plan-Curve input
   |
   +-- Divide + Sample (Count, GraphMapper-modulated t)
         |
         +-- Two phase-shifted wave lines (Z + amplitude params, GM-modulated)
               |
               +-- Loft to fin surfaces  -->  Fin Catalog (numbered)
                     |
                     +-- Per-fin Unroll  -->  Flat patterns (numbered, labeled)
                     |     |
                     |     +-- Distortion heatmap (preview)
                     |     +-- Kink detection (preview + cut hints)
                     |     +-- Material m^2 + roll-width grouping
                     |
                     +-- Per-fin Curvature analysis (3D)
                           |
                           +-- UV-spine lookup --> Curvature value at each flat-pattern point
                                 |
                                 +-- Toolpath generation on flat pattern
                                       (contour | zigzag | spiral, density, dash)
                                       |
                                       +-- Per-vertex Plane + curvature->speed scalar
                                             |
                                             +-- (Plane, speed) tuple output
                                                   --> downstream robot plugin
```

**Critical path** (Project Core Value: "Plan-Kurve rein → Toolpaths mit modulierten Geschwindigkeiten raus"):
`Plan-Curve → Fins → Unroll → Curvature → Toolpath → (Plane, speed)`

Everything off this path is supporting — m² quantification, distortion preview, kink detection, dash patterns. Useful, but if Term-3 demos in two weeks, the critical path ships first.

---

## MVP Recommendation

Ship in roughly this order:

1. **Plan-Curve → Fin generation** (atomic components: Divide, WaveLine, PhaseShift, Loft) — gets the form-language working
2. **Fin Catalog** (numbered DataTree out)
3. **Unroll per fin** + label + distortion preview (drop-in from `55_C#_GH_Editor`)
4. **Curvature analysis on 3D fin** + UV-lookup to flat (drop-in + glue)
5. **Toolpath: contour pattern** on flat (one path type only; zigzag/spiral are Phase 2)
6. **Curvature → speed mapping** + `(Plane, speed)` output — **this is the core deliverable**
7. **Material m² + roll-width grouping** — cheap to add, high studio-value
8. Three demo `.gh` files: line, S-curve, semicircle

**Defer to Phase 2:**
- Zigzag and spiral toolpath patterns (contour first; user can hand-roll the others initially)
- Kink detection on flat (only matters if the studio finds non-developable fins in practice — validate first)
- Dash-pattern on toolpath (matters for actual robot run, not for Term-3 deliverable which is the data)
- Per-fin OBB nesting hints
- Compiled `.gha` and Yak distribution (after MVP works as script pack)

**Do not build until validated:**
- Anything in the Anti-Features table
- Anything that is not on the critical-path or doesn't have an explicit `PROJECT.md` requirement

---

## Confidence Notes

- **HIGH** for table-stakes UX patterns (component naming, tab grouping, help text, baking-with-group, dedicated layer): well-documented GH community conventions, multiple sources agree.
- **HIGH** for table-stakes form-generation features: directly mirror `felted pattern base.gh` and `PROJECT.md` Active reqs.
- **HIGH** for unroll/flatten/curvature/kink/dash table stakes: all already implemented in `55_C#_GH_Editor` and listed in `PROJECT.md` lines 53–58.
- **MEDIUM** for the differentiator framing: there is no public prior art for curvature→needle-felting-speed mapping in GH plugins, so "differentiator" is asserted from absence-of-evidence + the IAAC research thesis. This is intentional — it's the project's research bet.
- **HIGH** for anti-features: every entry is grounded in `PROJECT.md`'s explicit Out-of-Scope list or in well-known scope traps (RAPID export, nesting, mega-components).
- **MEDIUM** for the toolpath-pattern selection (contour vs zigzag vs spiral): industry-standard but the choice that suits felting is unverified — `contour` is the safest first bet because it follows surface curvature naturally.

---

## Sources

- [Unroll - FabTools (Grasshopper Docs)](https://grasshopperdocs.com/components/fabtools/unroll.html)
- [DevSrf - Surface flatten preserving rulings (Grasshopper3d)](https://www.grasshopper3d.com/group/devsrf)
- [Best plugin or component for unfolding surfaces (McNeel Forum)](https://discourse.mcneel.com/t/best-plugin-or-component-for-unfolding-surfaces-closed-meshed/162013)
- [Unroll, Smash, Flatten and squish components (McNeel Developer Forum)](https://discourse.mcneel.com/t/unroll-smash-flatten-and-squish-components-for-grasshopper/188044)
- [Bark-beetle parametric toolpaths (GitHub - fellesverkstedet)](https://github.com/fellesverkstedet/Bark-beetle-parametric-toolpaths)
- [Caterpillar GCode plugin for Grasshopper (3DPrint.com article)](https://3dprint.com/243009/caterpillar-powerful-grasshopper-plug-in-for-greater-customization-3d-printing/)
- [Continuous Contour-Zigzag Hybrid Toolpath (ScienceDirect, 2022)](https://www.sciencedirect.com/science/article/abs/pii/S2214860422002226)
- [Grasshopper best practices (Modelical)](https://www.modelical.com/en/best-practices-in-grasshopper/)
- [How to Group Components in Grasshopper (Hopific)](https://hopific.com/how-to-group-components-in-grasshopper/)
- [How to bake geometry in Grasshopper (Hopific)](https://hopific.com/how-to-bake-in-grasshopper/)
- [Mastering the Grasshopper Interface (Hopific)](https://hopific.com/the-grasshopper-interface-a-beginners-guide/)
- [Best practices - organization of components (Grasshopper3d forum)](https://www.grasshopper3d.com/forum/topics/best-practices-organization-of-components-definitions-and-files)
- [RobotComponents v4.1.0 (GitHub)](https://github.com/RobotComponents/RobotComponents)
- [visose/Robots (GitHub)](https://github.com/visose/Robots)
- Project context: `D:\Projekte\SynologyDrive\58_Living_Fibers_GH_Plugin\.planning\PROJECT.md`
- Stack context: `D:\Projekte\SynologyDrive\58_Living_Fibers_GH_Plugin\.planning\research\STACK.md`
- Existing reusable scripts: `D:\Projekte\SynologyDrive\55_C#_GH_Editor\projects\unroll-surfaces\`
