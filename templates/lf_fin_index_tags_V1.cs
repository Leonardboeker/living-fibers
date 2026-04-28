// lf_fin_index_tags_V1 -- TextDot per fin with index label
// Phase 02-03 / CAT-03
//
// GH Inputs:
//   fin_tree (DataTree<Brep>)  -- from lf_fin_array_V1.F
//   anchor   (int)             -- 0 = bbox center, 1 = bbox top-center
//                                 (default 1, easier to read in viewport)
// GH Outputs:
//   T (DataTree<TextDot>) -- one TextDot per branch, on the same {fin_index} path
//
// User toggles GH preview on this component to show/hide indices in viewport.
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
private void RunScript(DataTree<Brep> fin_tree, int anchor, ref object T)
{
  // 1. Null guard
  if (fin_tree == null || fin_tree.BranchCount == 0) { T = null; return; }

  // 2. Build TextDot tree on the same {fin_index} schema
  DataTree<TextDot> tree_dots = new DataTree<TextDot>();

  for (int i = 0; i < fin_tree.BranchCount; i++)
  {
    GH_Path p = fin_tree.Path(i);
    List<Brep> branch = fin_tree.Branch(p);

    if (branch.Count == 0 || branch[0] == null)
    {
      tree_dots.Add(null, p);
      continue;
    }

    Brep b = branch[0];
    BoundingBox bb = b.GetBoundingBox(true);

    Point3d loc;
    if (anchor == 1)
    {
      loc = new Point3d(bb.Center.X, bb.Center.Y, bb.Max.Z);
    }
    else
    {
      loc = bb.Center;
    }

    TextDot dot = new TextDot(i.ToString(), loc);
    tree_dots.Add(dot, p);
  }

  // --- outputs ---
  T = (object)tree_dots;
}
}
