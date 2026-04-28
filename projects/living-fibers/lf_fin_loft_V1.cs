// lf_fin_loft_V1 -- degree-1 V (ruled) loft of wave_a[i] + wave_b[i] per sample
// Phase 02-02 / FORM-06
//
// GH Inputs:
//   wave_a (List<PolylineCurve>) -- first wave-line set (from lf_wave_line_V1.W)
//   wave_b (List<PolylineCurve>) -- phase-shifted wave-line set (from lf_wave_phase_shift_V1.W)
// GH Outputs:
//   F (List<Brep>) -- one Brep per pair, length = wave_a.Count. Null entries for failed lofts.
//
// Loft type: LoftType.Straight (degree-1 V) -- chosen for unrollability in Phase 3.
// See CONTEXT.md > Implementation Decisions > Loft & DataTree.
//
// Output is FLAT List<Brep>. The {fin_index} DataTree schema is set downstream in
// lf_fin_array_V1 (Plan 02-03), NOT here. Do NOT graft.
//
// ASCII only. ref object outputs. No inline-out-decls. No pattern matching.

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
private void RunScript(List<PolylineCurve> wave_a, List<PolylineCurve> wave_b, ref object F)
{
  // 1. Null / length guards
  if (wave_a == null || wave_b == null) { F = null; return; }
  if (wave_a.Count == 0 || wave_a.Count != wave_b.Count) { F = null; return; }

  List<Brep> result = new List<Brep>(wave_a.Count);

  for (int i = 0; i < wave_a.Count; i++)
  {
    PolylineCurve ca = wave_a[i];
    PolylineCurve cb = wave_b[i];
    if (ca == null || cb == null) { result.Add(null); continue; }

    Curve[] sections = new Curve[2];
    sections[0] = (Curve)ca;
    sections[1] = (Curve)cb;

    Brep[] lofted = Brep.CreateFromLoft(sections, Point3d.Unset, Point3d.Unset, LoftType.Straight, false);
    if (lofted == null || lofted.Length == 0) { result.Add(null); continue; }
    result.Add(lofted[0]);
  }

  // --- outputs ---
  F = (object)result;
}
}
