# C# Style Guide (Living Fibers GH Plugin)

Mandatory rules for every `.cs` file under `templates/` and `projects/living-fibers/`.
Pure ASCII. No emojis. Read this BEFORE writing C# in this repo.

## Section 1: Hard Rules

- ASCII only - no umlauts, em-dashes, smart quotes, or any non-ASCII byte anywhere in `.cs` files.
- All script-component outputs are `ref object A, ref object B, ...` - assign directly to A/B/C; never `return`.
- No `out var` - declare the type on a separate line BEFORE the method call.
- No pattern matching (`is Type t`, `switch` expressions, `when` clauses).
- No `record` types, no target-typed `new()`, no raw string literals (`"""..."""`).
- No string interpolation (`$"..."`) in geometry-critical paths - prefer `string.Format` or simple concat.
- No `while` loops for geometry iteration - use `for` with an explicit `int` index.
- File-name versioning suffix: `_V1`, `_V2`, etc. - never overwrite, never rename.
- Use `RhinoMath.ToRadians(deg)` - never `Math.PI / 180`.
- One task = one component. No mega-scripts that bundle form-gen + unroll + curvature + toolpath.

## Section 2: Why

Reference Pitfall #1 from `.planning/research/PITFALLS.md`: the Rhino 8 Roslyn editor accepts modern
C# but the Rhino 7 fallback (CodeDom, ~C# 6) and minor-version-skewed Rhino 8 builds (early 8.x
Roslyn, see McNeel forum reports of `Method not found: ImmutableArray.AsSpan`) reject it.
Collaborator handoff fails silently: the script runs on Leo's machine and crashes on a teammate's
slightly older Rhino. ASCII discipline also keeps regex/diff/forum-quoting tools sane (see
Pitfall #12, version drift). The `ref object` rule (Pitfall #2) prevents the most common
"runs but downstream is null" trap; muscle memory expects `return` semantics, but GH script
components require parameter assignment.

## Section 3: Output Template Skeleton

Every `.cs` file in `templates/` and `projects/living-fibers/` MUST be a full self-contained
SDK-Mode class. Body-only files break when opened directly in the Rhino 8 Script Editor
(see Section 3a). Copy-paste this skeleton as the starting point for every new script:

```csharp
// lf_<name>_V1 -- one-line purpose
// Phase XX-YY / REQ-ID
// ASCII only. No out var. ref object outputs.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

public class Script_Instance : GH_ScriptInstance
{
  private void RunScript(Curve plan, ref object A, ref object B)
  {
    // 1. Null guards with defaults
    if (plan == null) { A = null; B = null; return; }

    // 2. Build typed locals
    Curve plan_local = plan.DuplicateCurve();
    // ... work ...

    // 3. Compute results into typed locals (no boxing yet)
    Curve result_a = plan_local;
    double result_b = plan_local.GetLength();

    // --- outputs ---
    A = (object)result_a;
    B = (object)result_b;
  }
}
```

Notes on the skeleton:

- Null guards FIRST. Defaults assigned before any `return`.
- Build all results in typed locals; only box to `object` at the very end in a clearly marked
  `// --- outputs ---` block so the assignment is visually obvious.
- Never reassign A/B mid-function - assign exactly once at the bottom.
- Keep all 10 usings even if the script only needs 3 - cost of an unused using is zero,
  cost of a missing one is a broken paste.

## Section 3a: Why Body-Only Files Are Forbidden

Verified 2026-04-28 on Rhino 8.20+ during Phase 2 smoke test. Files that ship as
just `private void RunScript(...)` without the `using` block and `Script_Instance`
class wrapper FAIL when Leo opens them directly in the Rhino 8 Script Editor:

- `CS0106: The modifier 'private' is not valid for this item` (`private` is illegal at top level)
- `CS0246: type or namespace 'Curve' / 'Point3d' / 'Brep' / 'List<>' / ... could not be found`
- `CS0103: name 'Math' does not exist in the current context`

The Rhino 8 Script Editor does NOT auto-inject usings for files opened from disk; the
class wrapper carries them. Source-of-truth: `55_C#_GH_Editor/grasshopper_csharp_learnings.md`
Section 19, "Important: Always Output Full Class".

## Section 4: Lint Check (forward-reference)

Plan 01-02 ships `scripts/lint-csharp.sh`. It greps every `.cs` file in `templates/` and
`projects/living-fibers/` for these patterns and exits non-zero on hits:

- `out var` (modern C# declaration form)
- `is X x` (pattern matching)
- ` => ` inside method bodies (switch-expression / lambda short form in geometry paths)
- `record ` (record types)
- `$"` (string interpolation in geometry-critical paths)
- non-ASCII bytes (`grep -P '[^\x00-\x7F]'`)

The pre-commit hook (also Plan 01-02) calls the lint script and refuses commits that fail it.
Override: `git commit --no-verify` if you really know what you are doing - but document why
in the commit message.

## Section 5: Pointers

- Source-of-truth for ALL Rhino/GH C# API rules: `D:/Projekte/SynologyDrive/55_C#_GH_Editor/grasshopper_csharp_learnings.md`
  (~2300 lines). Read FIRST before writing any geometry code.
- Convention origin: `D:/Projekte/SynologyDrive/55_C#_GH_Editor/CLAUDE.md` Critical Rules 1-10.
- Project anti-features (no mega-components, modular by design): `.planning/PROJECT.md` Key Decisions.
- Parallel-save rule (`templates/` AND `projects/living-fibers/`): `docs/CONTRIBUTING.md`.

<!-- generated 2026-04-28; sourced from 55_C#_GH_Editor/CLAUDE.md -->
