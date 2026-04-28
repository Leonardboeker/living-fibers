// lf_fin_catalog_V1 -- emit canonical numbered DataTree<Brep> with parallel index labels
// Phase 02-03 / CAT-01
//
// GH Inputs:
//   fin_tree (DataTree<Brep>) -- from lf_fin_array_V1.F
// GH Outputs:
//   Cat    (DataTree<Brep>)   -- pass-through of fin_tree (preserves {fin_index})
//   Labels (DataTree<string>) -- parallel tree, one string "fin_<i>" per branch
//   Count  (int)              -- total fin branches
//
// ASCII only. ref object outputs. No inline-out-decls. No pattern matching.

using Grasshopper;
using Grasshopper.Kernel.Data;

private void RunScript(DataTree<Brep> fin_tree, ref object Cat, ref object Labels, ref object Count)
{
  // 1. Null guard
  if (fin_tree == null || fin_tree.BranchCount == 0)
  {
    Cat = null;
    Labels = null;
    Count = 0;
    return;
  }

  // 2. Build parallel label tree on the same paths
  DataTree<string> labels = new DataTree<string>();
  for (int i = 0; i < fin_tree.BranchCount; i++)
  {
    GH_Path p = fin_tree.Path(i);
    labels.Add("fin_" + i.ToString(), p);
  }

  // --- outputs ---
  Cat = (object)fin_tree;
  Labels = (object)labels;
  Count = (object)fin_tree.BranchCount;
}
