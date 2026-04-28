// lf_fin_array_V1 -- apply Cull-Pattern (alt/even) to fin list, emit {fin_index} DataTree
// Phase 02-03 / FORM-07
//
// GH Inputs:
//   fins         (List<Brep>)   -- all candidate fins from lf_fin_loft_V1.F
//   cull_pattern (List<bool>)   -- true = keep, false = cull. Cycles to length of fins.
//                                  Default if null/empty: alternating { true, false }.
//   max_count    (int)          -- hard cap on emitted count (default 13 per CONTEXT.md
//                                  Linear-Array Count Default; <=0 disables cap)
// GH Outputs:
//   F   (DataTree<Brep>) -- surviving fins, branch path = {fin_index}, one Brep per branch
//   Idx (List<int>)      -- flat index list 0..N-1 (parallel to F branches)
//
// Schema contract: this component is the ONE place {fin_index} is set. Every Phase 3+ component
// inherits this schema. NEVER re-index downstream (Pitfall #3 / ARCHITECTURE.md anti-pattern 3).
//
// Empty branches: a null fin Brep stays in the tree as a null entry on its own branch --
// empty branches are NOT skipped (ARCHITECTURE.md tree rule 4).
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
private void RunScript(List<Brep> fins, List<bool> cull_pattern, int max_count, ref object F, ref object Idx)
{
  // 1. Null guard
  if (fins == null || fins.Count == 0) { F = null; Idx = null; return; }

  // 2. Default cull pattern: alternating { true, false }
  List<bool> pattern_local = cull_pattern;
  if (pattern_local == null || pattern_local.Count == 0)
  {
    pattern_local = new List<bool>();
    pattern_local.Add(true);
    pattern_local.Add(false);
  }

  // 3. Build the {fin_index} DataTree and parallel index list
  DataTree<Brep> tree = new DataTree<Brep>();
  List<int> idx_list = new List<int>();

  int branch = 0;
  for (int i = 0; i < fins.Count; i++)
  {
    bool keep = pattern_local[i % pattern_local.Count];
    if (!keep) continue;
    if (max_count > 0 && branch >= max_count) break;
    tree.Add(fins[i], new GH_Path(branch));
    idx_list.Add(branch);
    branch++;
  }

  // --- outputs ---
  F = (object)tree;
  Idx = (object)idx_list;
}
}
