# Machine Setup (Living Fibers GH Plugin)

One-time setup for any machine that opens this repo's `.gh` files or edits the C# scripts.
Pure ASCII. Run through this once per workstation.

## 1. Required Versions

- **Rhino: 8.20 or newer.** Earlier 8.x builds shipped a different Roslyn snapshot and observably
  failed on scripts using current BCL APIs (`Method not found: ImmutableArray.AsSpan`,
  see McNeel forum + Pitfall #12). Update via `Help -> Check for Updates` in Rhino.
- **Grasshopper:** bundled with Rhino 8; no separate install.
- **.NET:** whatever Rhino 8.20+ hosts (currently .NET 8.0.14). No separate user install needed.
- **Git for Windows:** required for the bash-based pre-commit hook (Plan 01-02).

Pinned minimum: `Rhino 8.20.x`. Raise this number only with team consensus, then update this doc.

## 2. Repo Paths

The repo lives at `D:/Projekte/SynologyDrive/58_Living_Fibers_GH_Plugin/` on Leo's machine.
Collaborators may clone it anywhere. **No absolute paths in C# code** - always resolve via
`Rhino.RhinoDoc.ActiveDoc.Path` or relative paths from there. If you spot a hardcoded
`D:/Projekte/...` in a script, file it as a bug (Pitfall: Pitfall section "Security Mistakes" in
research/PITFALLS.md).

## 3. Reuse Dependency: 55_C#_GH_Editor

Phase 3 onward wraps existing scripts from
`D:/Projekte/SynologyDrive/55_C#_GH_Editor/projects/unroll-surfaces/`. Two options:

- **Option A (recommended):** clone or sync `55_C#_GH_Editor` next to this repo so the
  unroll/curvature scripts are reachable as live source.
- **Option B:** copy the four reusable scripts into `templates/` here:
  - `surface_flatten_distortion_V1.cs`
  - `surface_curvature_mesh_V4.cs`
  - `surface_kink_detect_V1.cs`
  - `curve_dash_pattern_V2.cs`

Either way the parallel-save rule applies (see `docs/CONTRIBUTING.md`): every script lives in
both `templates/` AND `projects/living-fibers/`.

## 4. `09_Medien` Junction Setup (Synology-only convention)

The repo is on Synology Drive and follows the parent CLAUDE.md convention: `09_Medien` is a
**Windows junction** to `E:/Medien/58_Living_Fibers_GH_Plugin/`. Junctions are machine-local
reparse points - they do NOT travel through Synology sync to a teammate's machine.

On a fresh machine, recreate the junction (cmd.exe, NOT bash):

```cmd
rmdir "09_Medien"
mkdir "E:\Medien\58_Living_Fibers_GH_Plugin"
mklink /J "09_Medien" "E:\Medien\58_Living_Fibers_GH_Plugin"
```

If `E:\` does not exist on the workstation, point the junction at any large local path
(adjust both `mkdir` and `mklink /J` targets). Smoke test:

```bash
ls 09_Medien
```

If you see a permission error or "cannot find the path", the junction is broken - re-run the
`mklink /J` command above.

## 5. Plugin Assets Are NOT Under `09_Medien`

Plugin-functional assets - icons for the future `.gha`, manifest fragments, the small
demo `.gh` files - live in `assets/` (and `demo/` for the .gh files), at the repo root.
**Never** under `09_Medien`. Reason: Pitfall #9 - the junction breaks on collaborator machines
and Yak builds reference assets by relative path; assets under `09_Medien` would silently
disappear on any clone where the junction is not set up.

`09_Medien` is for renders, fabrication photos, video. Not for anything the build needs.

## 6. Smoke Test (first-time setup verification)

1. Open Rhino 8 (>= 8.20 - check `_Help -> About Rhinoceros`).
2. Type `_Grasshopper` to launch GH.
3. Drop a `C# Script` component onto the canvas.
4. Double-click - the editor that opens should be the **Roslyn-backed** one (multi-pane,
   IntelliSense squiggles, full class definition visible at the top).
5. If you see a small single-pane CodeDom-era editor, your Rhino is too old. Update.
6. Paste a one-liner like `A = (object)123;` into `RunScript`, F5 to re-solve, confirm the
   output panel shows `123`.

If all six steps pass: you are set up. Open `docs/CONTRIBUTING.md` next.

<!-- generated 2026-04-28 -->
