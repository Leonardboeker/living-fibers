// lf_loft_twist_check_V1 -- sanity check for twisted/invalid fin Breps
// Phase 02-02 / FORM-06 helper
//
// GH Inputs:
//   fins (List<Brep>) -- from lf_fin_loft_V1.F
// GH Outputs:
//   IsValid   (List<bool>)   -- Brep.IsValid per fin
//   IsTwisted (List<bool>)   -- true if normal flips along V (heuristic)
//   Areas     (List<double>) -- Brep.GetArea per fin (NaN if invalid)
//   Bad       (List<int>)    -- indices where IsValid=false OR IsTwisted=true
//
// Side effect: AddRuntimeMessage(Warning, ...) when Bad list is non-empty (Pitfall #4 surface).
//
// Heuristic: sample first face's normal at u=mid, v=0,0.25,0.5,0.75,1.0 (5 samples).
// If consecutive normals dot to a negative value, treat surface as twisted.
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
private void RunScript(List<Brep> fins, ref object IsValid, ref object IsTwisted, ref object Areas, ref object Bad)
{
  // 1. Null guard
  if (fins == null) { IsValid = null; IsTwisted = null; Areas = null; Bad = null; return; }

  List<bool> valid_list = new List<bool>(fins.Count);
  List<bool> twist_list = new List<bool>(fins.Count);
  List<double> area_list = new List<double>(fins.Count);
  List<int> bad_idx = new List<int>();

  for (int i = 0; i < fins.Count; i++)
  {
    Brep b = fins[i];
    if (b == null)
    {
      valid_list.Add(false);
      twist_list.Add(false);
      area_list.Add(double.NaN);
      bad_idx.Add(i);
      continue;
    }

    bool valid = b.IsValid;
    double area = valid ? b.GetArea() : double.NaN;

    // Twist heuristic: sample first face's normal at u=mid, v=0,0.25,0.5,0.75,1.0
    bool twisted = false;
    if (valid && b.Faces.Count > 0)
    {
      BrepFace f = b.Faces[0];
      Interval u_dom = f.Domain(0);
      Interval v_dom = f.Domain(1);
      double u_mid = u_dom.Mid;
      Vector3d prev_n = Vector3d.Unset;
      for (int s = 0; s < 5; s++)
      {
        double v_t = ((double)s) / 4.0;
        double v = v_dom.T0 + (v_dom.T1 - v_dom.T0) * v_t;
        Vector3d n = f.NormalAt(u_mid, v);
        if (n.IsValid && prev_n.IsValid)
        {
          if (n * prev_n < 0.0) { twisted = true; break; }
        }
        prev_n = n;
      }
    }

    valid_list.Add(valid);
    twist_list.Add(twisted);
    area_list.Add(area);
    if (!valid || twisted) bad_idx.Add(i);
  }

  // 2. Raise Grasshopper warning if any fin is bad
  if (bad_idx.Count > 0)
  {
    string msg = "Twisted/invalid fins at indices: " + string.Join(", ", bad_idx);
    Component.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, msg);
  }

  // --- outputs ---
  IsValid = (object)valid_list;
  IsTwisted = (object)twist_list;
  Areas = (object)area_list;
  Bad = (object)bad_idx;
}
}
