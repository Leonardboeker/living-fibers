# Technology Stack

**Project:** Living Fibers GH Plugin
**Researched:** 2026-04-28
**Overall confidence:** HIGH (Rhino/GH stack), MEDIUM (specific IRB 6700 robot-plugin coverage)

## Two-Phase Stack

This project has **two distinct stack profiles** because the MVP is a script-component pack and the compiled `.gha` only comes later. Treat them as separate dependency sets.

| Phase | Artifact | C# Surface | Compilation | Distribution |
|-------|----------|------------|-------------|--------------|
| **MVP — Script Pack** | `.cs` files loaded into GH C# Script components | `GH_ScriptInstance.RunScript`, all outputs `ref object` | In-process Roslyn (Rhino 8 built-in) | Manual paste into script components, files in `templates/` + `projects/living-fibers/` |
| **Later — Compiled Plugin** | `LivingFibers.gha` | Custom `GH_Component` subclasses | `dotnet build` against RhinoCommon/Grasshopper NuGet | Yak package via `_PackageManager` |

---

## Phase 1: MVP — Script-Component Stack

### Runtime
| Component | Version | Why |
|-----------|---------|-----|
| Rhino | 8.20+ | Bundles .NET 8.0.14, ships Roslyn-backed C# script component, supports `#r "nuget: ..."` directly in script (HIGH — McNeel docs) |
| Grasshopper | Bundled with Rhino 8 | C# script component is the new Roslyn editor (replaces Rhino 7 CodeDom-based one) (HIGH) |
| .NET | 8.0 (Rhino 8.20+) / 7.0 (older Rhino 8 builds) | Whatever Rhino 8 hosts; no separate install needed for script components (HIGH) |

### Language Constraints (project-imposed, NOT framework-imposed)
The script editor in Rhino 8 supports modern C# (string interpolation, records, pattern matching, `out var`, etc.). The user's `55_C#_GH_Editor` convention deliberately restricts the surface to:

- **ASCII-only** in source (no umlauts, no smart quotes, no em-dashes)
- **No `out var`** — declare locals before the call
- **No pattern matching** (`is X x`, switch expressions)
- **All outputs as `ref object`** in `RunScript(... ref object A, ref object B)`
- **SDK-Mode** (default for C# Script in Rhino 8) — implements `GH_ScriptInstance.RunScript`

**Rationale:** keeps every script paste-compatible with the legacy Rhino 7 / older C# component as a fallback, and makes regex/diff tooling (and copy-paste into forum posts) reliable. **Do not deviate** without Leo's sign-off — this is enforced across `55_C#_GH_Editor`.

### Libraries (used inside script components)
| Library | Version | Purpose | Source |
|---------|---------|---------|--------|
| `RhinoCommon` | Bundled with Rhino 8 | Geometry: `Curve`, `Surface`, `Brep`, `Mesh`, `Vector3d`, `Plane` | Already loaded by host |
| `Grasshopper` (`Grasshopper.dll`, `GH_IO.dll`) | Bundled | `GH_ScriptInstance` base, `DataTree<T>`, `GH_Path` | Already loaded by host |
| `System.Linq` / `System.Collections.Generic` | .NET BCL | Standard | Already loaded |

**No external NuGet dependencies for MVP.** All compute (unroll, curvature, kink detection, dash patterns) is reusable from `55_C#_GH_Editor/projects/unroll-surfaces/` — pure RhinoCommon.

### IDE / Authoring
| Tool | Use | Why |
|------|-----|-----|
| **Rhino 8 built-in C# Script Editor** (Roslyn) | Primary editing surface for the MVP | Live error squiggles, IntelliSense against RhinoCommon, F5 to re-solve, no build step (HIGH) |
| VS Code (optional) | External editing of the `.cs` files in `templates/` and `projects/living-fibers/` for git diffs and Claude-assisted refactors | The script files exist as plain `.cs` outside Rhino too |
| Visual Studio / JetBrains Rider | **Not needed for MVP** | Only relevant once you compile to `.gha` |

### What NOT to Use (MVP)
- `BetterScriptComponent` (third-party Roslyn wrapper) — Rhino 8's native script component is already Roslyn-based; the wrapper exists for Rhino 7 (HIGH).
- Rhino 7 `RhinoCommon` patterns: deprecated `Curve.CreateInterpolatedCurve` overloads removed, old `MeshingParameters` defaults differ. Use Rhino 8 APIs.
- C# scripting via IronPython / GhPython — wrong language for this project's reuse goals.
- `Microsoft.CodeAnalysis` direct deps — Rhino hosts Roslyn already.

---

## Phase 2: Compiled `.gha` Plugin Stack

### Project Setup
| Tool | Version | Purpose | Confidence |
|------|---------|---------|------------|
| **.NET SDK** | 8.0.x | Build host, `dotnet new`, `dotnet build` | HIGH |
| **`Rhino.Templates` dotnet template pack** | Latest (2025) | `dotnet new rhinoplugin`, `dotnet new grasshopper` | HIGH — McNeel maintains this |
| **`McNeel.Rhino7Templates2022` VSIX** | Updated for Rhino 8 | Visual Studio "New Project" templates ("RhinoCommon Plug-In", "Grasshopper Plug-In") | HIGH |
| **RhinoVisualStudioExtensions** (`mcneel/RhinoVisualStudioExtensions`) | Latest | F5-debug-into-Rhino, sets `<StartProgram>` to `Rhino.exe` | HIGH |

### NuGet Dependencies (in `.csproj`)
| Package | Version | Purpose |
|---------|---------|---------|
| `RhinoCommon` | `8.0.*` (or `[8.0,9.0)`) | Rhino API, marked `<Private>false</Private>` (don't copy to output) |
| `Grasshopper` | `8.0.*` | Grasshopper SDK (`GH_Component`, `GH_Param`, etc.), `<Private>false</Private>` |
| `Rhino.Inside` | only if needed for headless/embedded — **not needed here** | — |

### Target Framework
| Scenario | TFM | Rationale |
|----------|-----|-----------|
| **Recommended for this project** | `net7.0` (single-target) | Rhino 8 is the ONLY target; no Rhino 7 user base, Mac compatibility comes for free, simpler build (HIGH per McNeel "Moving to .NET Core" guide) |
| Alternative if Rhino 7 support ever needed | `net48;net7.0` (multi-target) | `.NET Framework 4.8` for Rhino 7, `.NET 7.0` for Rhino 8+ |

**Note:** Rhino 8.20+ runs on .NET 8 but plugins compiled for `net7.0` continue to work — no need to bump TFM unless you adopt .NET 8-only APIs.

### Project Structure (when compiling)
```
LivingFibers/
  LivingFibers.csproj          (TargetFramework=net7.0, OutputType=Library, TargetExt=.gha)
  LivingFibersInfo.cs          (GH_AssemblyInfo subclass)
  Components/
    FinGeneratorComponent.cs
    UnrollFinComponent.cs
    CurvatureSpeedMapComponent.cs
    ...
  Properties/
    AssemblyInfo.cs
  manifest.yml                  (for Yak)
  icon.png
```

### Build & Distribution
| Tool | Purpose |
|------|---------|
| `dotnet build -c Release` | Produces `.gha` |
| **Yak** (`yak build`, `yak push`) | Packaging + publish to McNeel package server, distributed via Rhino's `_PackageManager` (HIGH) |
| `manifest.yml` | Yak metadata (id, version, authors, description, icon, url) |
| `Paramdigma/setup-yak` GitHub Action | Optional CI publishing |

### IDE
| Option | Recommendation |
|--------|----------------|
| **Visual Studio 2022 Community** (Windows) | Primary recommendation. Best Rhino debugging via `RhinoVisualStudioExtensions` (F5 launches Rhino, attaches debugger). HIGH |
| **JetBrains Rider** | Works fine, community has setup notes; manual debug-target config needed |
| **VS Code + C# Dev Kit** | Builds fine, debugging into Rhino is fiddly — not recommended for `.gha` work |

---

## Robotic Toolpath Plugins (Deferred Phase — ABB IRB 6700)

This phase is **out of scope** for the MVP, but stack pre-selection matters because the toolpath data structures (modulated-speed polylines on flat patterns) should be designed with the eventual robot-plugin consumer in mind.

### Comparison

| Plugin | Latest | License | ABB Support | IRB 6700 | Rhino 8 | Notes |
|--------|--------|---------|-------------|----------|---------|-------|
| **Robot Components** (`RobotComponents/RobotComponents`) | v4.1.0 (Mar 2026) | GPL-3.0 | Native, primary focus | "40+ predefined ABB robots" — IRB 6700 not explicitly listed in README but the family is standard ABB and custom-model definitions are supported | v4 = Rhino 8+ (HIGH) | RAPID code generation, 6-axis kinematics, external axes, IRC5/OmniCore real-time link via ABB PC SDK 2025.3. Built and tested against current ABB SDK. **Recommended primary.** |
| **Robots** (`visose/Robots`) | 1.9.0 / Robots2025.1 (Mar 2025) | MIT | ABB + KUKA + UR + Staubli + Doosan + Franka | Generic ABB support; specific IRB 6700 not enumerated, but custom robot XML allows defining any 6-axis ABB | Rhino 7+8 (HIGH) | More multi-vendor; lighter than Robot Components. Good fallback. Installed via `_PackageManager`. |
| **Machina** | Active but slower-moving | MIT | ABB, KUKA, UR | Generic | Rhino 7/8 | Real-time streaming via Machina-Bridge; oriented to action-based control rather than offline RAPID generation. **Less suited** for offline toolpath export. |
| **TACO-ABB** | Older | Free | ABB-only | Unclear | Rhino 7 era | Simulation-focused, less actively maintained — not recommended. |
| **KUKA\|prc** | Commercial | Paid | KUKA-only | N/A | — | Wrong vendor. |

**MEDIUM confidence on IRB 6700-specific support** — neither Robot Components' nor visose/Robots' README enumerates IRB 6700 explicitly, but both ship custom-robot XML definitions and the IRB 6700 is a mainstream ABB 6-axis arm with publicly available DH parameters from ABB's product manual. Adding it as a custom model is a half-day task in either plugin.

### Recommendation for Deferred Phase

**Primary: Robot Components (v4.1.0+).** Reasons:
1. Native RAPID code generation, IRC5/OmniCore controller link, ABB PC SDK 2025.3 — most current.
2. ABB-first design philosophy (the project ships ABB models, others are afterthoughts).
3. Custom-model support means IRB 6700 can be added if not preinstalled.
4. C# / Python API for programmatic use → fits the existing C# script convention if a custom export component is needed.

**Backup: visose/Robots.** Lighter, MIT-licensed (vs Robot Components GPL-3.0 — relevant if the plugin is ever distributed commercially), and same Rhino 8 compatibility.

**Avoid:** Machina (not offline-toolpath-oriented), TACO-ABB (stale), KUKA|prc (wrong vendor).

### Speed-Modulation Pipeline (Deferred Phase Sketch)

Both plugins accept polylines + per-target speed overrides:
- Robot Components: `Speed Data` per `Movement` target → maps directly to RAPID `v100`/`v500` etc. (HIGH).
- visose/Robots: `Speed` parameter on `Target`, custom interpolation supported.

Project's curvature→speed scalar (slow=high curvature, fast=low) becomes a per-target `Speed` value. **Output of this project = list of `(Plane, speed)` tuples** — keep this datatype simple (no plugin-specific types in MVP) so either plugin can consume it later.

---

## Reusing `55_C#_GH_Editor` Scripts

Existing scripts (per `PROJECT.md` lines 53-58):
- `surface_flatten_distortion_V1.cs`
- `surface_curvature_heatmap_V1.cs`, `surface_curvature_mesh_V1..V4.cs`
- `surface_kink_detect_V1.cs`, `surface_flatten_kink_lines_V1.cs`
- `curve_dash_pattern_V1..V2.cs`
- `surface_uv_spine_flatten_V1.cs`

**Stack implication:** these are pure-RhinoCommon C# Script-Component files. They drop in unchanged. Their convention (ASCII, no `out var`, `ref object` outputs) is the project's **binding style guide** — confirm before deviating.

**Pre-flight rule (per `55_C#_GH_Editor/CLAUDE.md`):** always read `grasshopper_csharp_learnings.md` (2300+ lines) before writing a new script. Treat it as the local API reference.

---

## Installation / First-Time Setup

### MVP (script-pack only)
```text
1. Install Rhino 8.20+ (https://www.rhino3d.com/download/)
2. Open Grasshopper, drop a "C# Script" component
3. Paste any .cs from templates/ — it runs.
   No NuGet, no build, no IDE setup needed.
```

### Compiled .gha (deferred)
```bash
# install dotnet templates once
dotnet new install Rhino.Templates

# scaffold
dotnet new grasshopper -n LivingFibers
cd LivingFibers

# build
dotnet build -c Release
# produces bin/Release/net7.0/LivingFibers.gha

# package & publish (Yak)
yak build
yak push LivingFibers-x.y.z-rh8_0-any.yak
```

### Robot phase (deferred)
```text
In Rhino 8: _PackageManager → search "Robot Components" → Install
(or "Robots" by visose for the alternative)
```

---

## Alternatives Considered

| Category | Recommended | Alternative | Why Not Recommended |
|----------|-------------|-------------|--------------------|
| MVP language | C# (script component) | GhPython / IronPython | User has existing C# library in `55_C#_GH_Editor`; reuse is mandatory. |
| MVP language | C# (script component) | CPython 3 in Rhino 8 | Possible but breaks reuse with `55_C#_GH_Editor`. |
| Build target (later) | `net7.0` single | `net48;net7.0` multi-target | No Rhino 7 user base — wasted complexity. |
| Plugin form (later) | Compiled `.gha` | Yak-distributed script-pack | `.gha` is the standard for shipped Grasshopper plugins; loose `.cs` files don't go through `_PackageManager`. |
| IDE | VS 2022 + Rhino VSIX | Rider | VSIX integration with Rhino debug launch is smoother in VS 2022. |
| Robot plugin | Robot Components | KUKA\|prc | KUKA-only; project targets ABB. |
| Robot plugin | Robot Components | Machina | Streaming-oriented, weaker offline RAPID export. |

---

## Confidence Assessment

| Area | Confidence | Source |
|------|------------|--------|
| Rhino 8 / .NET 8 runtime + .NET 7 plugin TFM guidance | HIGH | McNeel "Moving to .NET Core" guide (official) |
| C# Script component is Roslyn-based in Rhino 8 | HIGH | McNeel scripting docs + community confirmation |
| `dotnet new` Rhino templates available | HIGH | `mcneel/RhinoVisualStudioExtensions` repo + dev docs |
| Yak as standard distribution | HIGH | McNeel Package Manager docs |
| Robot Components v4.1.0 (Mar 2026), Rhino 8+, ABB PC SDK 2025.3 | HIGH | RobotComponents GitHub + grasshopperdocs.com |
| visose/Robots 1.9.0 / Robots2025.1 (Mar 2025), Rhino 7+8 | HIGH | visose/Robots GitHub releases |
| **Specific IRB 6700 preinstalled in Robot Components** | MEDIUM | Not explicitly enumerated in README; "40+ ABB models" phrasing is ambiguous. Custom-model XML support means it's addable in any case. |
| Project's ASCII / no-`out var` / `ref object` constraints | HIGH | Project-imposed convention from `55_C#_GH_Editor/CLAUDE.md` |

---

## Sources

- [Rhino - Moving to .NET Core](https://developer.rhino3d.com/guides/rhinocommon/moving-to-dotnet-core/)
- [Rhino - Grasshopper Scripting: C#](https://developer.rhino3d.com/guides/scripting/scripting-gh-csharp/)
- [Rhino - Creating a Grasshopper Plug-In Package (Yak)](https://developer.rhino3d.com/guides/yak/creating-a-grasshopper-plugin-package/)
- [Rhino - The Anatomy of a Yak Package](https://developer.rhino3d.com/guides/yak/the-anatomy-of-a-package/)
- [mcneel/RhinoVisualStudioExtensions (GitHub)](https://github.com/mcneel/RhinoVisualStudioExtensions)
- [mcneel/rhino-developer-samples (GitHub)](https://github.com/mcneel/rhino-developer-samples)
- [RobotComponents/RobotComponents (GitHub) — v4.1.0](https://github.com/RobotComponents/RobotComponents)
- [visose/Robots (GitHub) — v1.9.0 / Robots2025.1](https://github.com/visose/Robots)
- [Robot Components - Grasshopper Docs](https://grasshopperdocs.com/addons/robot-components.html)
- [ABB IRB 6700 Product Specification (ABB library)](https://library.abb.com/r?cid=9AAC177227)
- [Paramdigma/setup-yak — GitHub Action for Yak](https://github.com/Paramdigma/setup-yak)
