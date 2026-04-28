<!-- GSD:project-start source:PROJECT.md -->
## Project

**Living Fibers GH Plugin**

Ein Grasshopper-Skript-Pack (später kompiliertes .gha-Plugin) für Rhino 8, das Architekt:innen und Designer:innen erlaubt, aus einer beliebigen Plan-Kurve im Grundriss (gerade, geschwungen, geschlossen) eine Familie vertikaler Wellen-Fin-Lamellen aus Wollfilz zu generieren — inklusive Unroll, Materialbedarf, Krümmungs-Analyse und modulierten Filz-Toolpaths. Entwickelt im Studio-Projekt **Living Fibers** (IAAC Barcelona, MAA/MRAC, Term 2-3 2025/2026, Gruppe 1: Brooklyn Edsall, Elias El Asmar, Nikolaos Kalaitzidis, Nisanth Anil Menon, Leo).

**Core Value:** **Eine Plan-Kurve rein → Toolpaths mit modulierten Geschwindigkeiten raus.** Wenn alles andere wackelt, muss diese Pipeline durchlaufen.

### Constraints

- **Tech-Stack**: Rhino 8 + Grasshopper, C#-Script-Komponenten (Roslyn) — MVP. GHA-Plugin später.
- **Code-Stil**: ASCII-only, keine modernen C#-Features (kein `out var`, kein Pattern-Matching), `ref object` Outputs.
- **Modularität**: kleinteilig, eine Komponente pro Aufgabe.
- **Wiederverwendung**: existierende Skripte aus `55_C#_GH_Editor` einbauen, nicht neu schreiben.
- **Speicherorte**: Skripte parallel in `templates/` und `projects/living-fibers/` (Konvention aus 55_C#_GH_Editor).
- **Roboter-Ziel (für spätere Phase)**: ABB IRB 6700, voraussichtlich via PRC oder Robots-ABB.
- **Material**: rohe katalanische Wolle, Filzbahnen (Standard-Bahnbreiten in Material-Phase festzulegen).
- **Sync**: Projekt liegt auf Synology Drive — keine Build-Artefakte (`bin/`, `obj/`, `.gha`) committen, ist in `.gitignore`.
<!-- GSD:project-end -->

<!-- GSD:stack-start source:research/STACK.md -->
## Technology Stack

## Two-Phase Stack
| Phase | Artifact | C# Surface | Compilation | Distribution |
|-------|----------|------------|-------------|--------------|
| **MVP — Script Pack** | `.cs` files loaded into GH C# Script components | `GH_ScriptInstance.RunScript`, all outputs `ref object` | In-process Roslyn (Rhino 8 built-in) | Manual paste into script components, files in `templates/` + `projects/living-fibers/` |
| **Later — Compiled Plugin** | `LivingFibers.gha` | Custom `GH_Component` subclasses | `dotnet build` against RhinoCommon/Grasshopper NuGet | Yak package via `_PackageManager` |
## Phase 1: MVP — Script-Component Stack
### Runtime
| Component | Version | Why |
|-----------|---------|-----|
| Rhino | 8.20+ | Bundles .NET 8.0.14, ships Roslyn-backed C# script component, supports `#r "nuget: ..."` directly in script (HIGH — McNeel docs) |
| Grasshopper | Bundled with Rhino 8 | C# script component is the new Roslyn editor (replaces Rhino 7 CodeDom-based one) (HIGH) |
| .NET | 8.0 (Rhino 8.20+) / 7.0 (older Rhino 8 builds) | Whatever Rhino 8 hosts; no separate install needed for script components (HIGH) |
### Language Constraints (project-imposed, NOT framework-imposed)
- **ASCII-only** in source (no umlauts, no smart quotes, no em-dashes)
- **No `out var`** — declare locals before the call
- **No pattern matching** (`is X x`, switch expressions)
- **All outputs as `ref object`** in `RunScript(... ref object A, ref object B)`
- **SDK-Mode** (default for C# Script in Rhino 8) — implements `GH_ScriptInstance.RunScript`
### Libraries (used inside script components)
| Library | Version | Purpose | Source |
|---------|---------|---------|--------|
| `RhinoCommon` | Bundled with Rhino 8 | Geometry: `Curve`, `Surface`, `Brep`, `Mesh`, `Vector3d`, `Plane` | Already loaded by host |
| `Grasshopper` (`Grasshopper.dll`, `GH_IO.dll`) | Bundled | `GH_ScriptInstance` base, `DataTree<T>`, `GH_Path` | Already loaded by host |
| `System.Linq` / `System.Collections.Generic` | .NET BCL | Standard | Already loaded |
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
### Project Structure (when compiling)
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
## Robotic Toolpath Plugins (Deferred Phase — ABB IRB 6700)
### Comparison
| Plugin | Latest | License | ABB Support | IRB 6700 | Rhino 8 | Notes |
|--------|--------|---------|-------------|----------|---------|-------|
| **Robot Components** (`RobotComponents/RobotComponents`) | v4.1.0 (Mar 2026) | GPL-3.0 | Native, primary focus | "40+ predefined ABB robots" — IRB 6700 not explicitly listed in README but the family is standard ABB and custom-model definitions are supported | v4 = Rhino 8+ (HIGH) | RAPID code generation, 6-axis kinematics, external axes, IRC5/OmniCore real-time link via ABB PC SDK 2025.3. Built and tested against current ABB SDK. **Recommended primary.** |
| **Robots** (`visose/Robots`) | 1.9.0 / Robots2025.1 (Mar 2025) | MIT | ABB + KUKA + UR + Staubli + Doosan + Franka | Generic ABB support; specific IRB 6700 not enumerated, but custom robot XML allows defining any 6-axis ABB | Rhino 7+8 (HIGH) | More multi-vendor; lighter than Robot Components. Good fallback. Installed via `_PackageManager`. |
| **Machina** | Active but slower-moving | MIT | ABB, KUKA, UR | Generic | Rhino 7/8 | Real-time streaming via Machina-Bridge; oriented to action-based control rather than offline RAPID generation. **Less suited** for offline toolpath export. |
| **TACO-ABB** | Older | Free | ABB-only | Unclear | Rhino 7 era | Simulation-focused, less actively maintained — not recommended. |
| **KUKA\|prc** | Commercial | Paid | KUKA-only | N/A | — | Wrong vendor. |
### Recommendation for Deferred Phase
### Speed-Modulation Pipeline (Deferred Phase Sketch)
- Robot Components: `Speed Data` per `Movement` target → maps directly to RAPID `v100`/`v500` etc. (HIGH).
- visose/Robots: `Speed` parameter on `Target`, custom interpolation supported.
## Reusing `55_C#_GH_Editor` Scripts
- `surface_flatten_distortion_V1.cs`
- `surface_curvature_heatmap_V1.cs`, `surface_curvature_mesh_V1..V4.cs`
- `surface_kink_detect_V1.cs`, `surface_flatten_kink_lines_V1.cs`
- `curve_dash_pattern_V1..V2.cs`
- `surface_uv_spine_flatten_V1.cs`
## Installation / First-Time Setup
### MVP (script-pack only)
### Compiled .gha (deferred)
# install dotnet templates once
# scaffold
# build
# produces bin/Release/net7.0/LivingFibers.gha
# package & publish (Yak)
### Robot phase (deferred)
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
<!-- GSD:stack-end -->

<!-- GSD:conventions-start source:CONVENTIONS.md -->
## Conventions

Conventions not yet established. Will populate as patterns emerge during development.
<!-- GSD:conventions-end -->

<!-- GSD:architecture-start source:ARCHITECTURE.md -->
## Architecture

Architecture not yet mapped. Follow existing patterns found in the codebase.
<!-- GSD:architecture-end -->

<!-- GSD:workflow-start source:GSD defaults -->
## GSD Workflow Enforcement

Before using Edit, Write, or other file-changing tools, start work through a GSD command so planning artifacts and execution context stay in sync.

Use these entry points:
- `/gsd:quick` for small fixes, doc updates, and ad-hoc tasks
- `/gsd:debug` for investigation and bug fixing
- `/gsd:execute-phase` for planned phase work

Do not make direct repo edits outside a GSD workflow unless the user explicitly asks to bypass it.
<!-- GSD:workflow-end -->



<!-- GSD:profile-start -->
## Developer Profile

> Profile not yet configured. Run `/gsd:profile-user` to generate your developer profile.
> This section is managed by `generate-claude-profile` -- do not edit manually.
<!-- GSD:profile-end -->
