// lf_fin_metadata_V1 -- emit parallel metadata trees with {fin_index} schema
// Phase 02-03 / CAT-02
//
// GH Inputs:
//   fin_tree (DataTree<Brep>) -- from lf_fin_array_V1.F
// GH Outputs:
//   Srf  (DataTree<Surface>)    -- first face's UnderlyingSurface per fin (null if invalid)
//   Idx  (DataTree<int>)        -- branch-index integer per branch
//   BBox (DataTree<Box>)        -- axis-aligned bounding box per fin
//
// All three trees share the SAME GH_Path schema as fin_tree. NO custom IGH_Goo wrapper.
// Per ARCHITECTURE.md Pattern 2 (Side-Channel Data via Parallel Trees).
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
private void RunScript(DataTree<Brep> fin_tree, ref object Srf, ref object Idx, ref object BBox)
{
  // 1. Null guard
  if (fin_tree == null || fin_tree.BranchCount == 0)
  {
    Srf = null;
    Idx = null;
    BBox = null;
    return;
  }

  // 2. Init three parallel trees
  DataTree<Surface> tree_srf = new DataTree<Surface>();
  DataTree<int> tree_idx = new DataTree<int>();
  DataTree<Box> tree_bbox = new DataTree<Box>();

  // 3. Walk branches; share path with fin_tree
  for (int i = 0; i < fin_tree.BranchCount; i++)
  {
    GH_Path p = fin_tree.Path(i);
    List<Brep> branch = fin_tree.Branch(p);

    if (branch.Count == 0 || branch[0] == null)
    {
      tree_srf.Add(null, p);
      tree_idx.Add(i, p);
      tree_bbox.Add(Box.Empty, p);
      continue;
    }

    Brep b = branch[0];
    Surface s = (b.Faces.Count > 0) ? b.Faces[0].UnderlyingSurface() : null;
    BoundingBox bb = b.GetBoundingBox(true);
    Box box_oriented = new Box(bb);

    tree_srf.Add(s, p);
    tree_idx.Add(i, p);
    tree_bbox.Add(box_oriented, p);
  }

  // --- outputs ---
  Srf = (object)tree_srf;
  Idx = (object)tree_idx;
  BBox = (object)tree_bbox;
}
}
