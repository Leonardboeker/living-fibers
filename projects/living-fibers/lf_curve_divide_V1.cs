// lf_curve_divide_V1 -- Plan-Curve to N sample points + parameters
// Phase 02-01 / FORM-02
//
// GH Inputs:
//   plan  (Curve)      -- open, curved, or closed plan curve in mm
//   count (int)        -- number of samples (default 70 per CONTEXT.md)
// GH Outputs:
//   P (List<Point3d>)  -- sample points along the curve, count+1 if includeEnds
//   T (List<double>)   -- corresponding curve parameters in plan.Domain
//   N (List<Vector3d>) -- unit tangent at each sample (for downstream wave-line frame)
//
// ASCII only. ref object outputs. No `out`+`var`. No pattern matching.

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
private void RunScript(Curve plan, int count, ref object P, ref object T, ref object N)
{
  // 1. Null / zero guards with defaults
  if (plan == null || count < 2) { P = null; T = null; N = null; return; }

  // 2. Work on a duplicated curve to avoid side effects on the GH input
  Curve plan_local = plan.DuplicateCurve();

  // 3. DivideByCount uses an out-parameter overload. Per the no-`out`-`var` rule,
  //    declare the local on a separate line BEFORE the call.
  Point3d[] pts_arr = null;
  double[] params_arr = plan_local.DivideByCount(count, true, out pts_arr);

  // 4. Defensive fallback: some closed/degenerate curves can yield null arrays.
  if (params_arr == null || pts_arr == null) { P = null; T = null; N = null; return; }

  // 5. Build typed locals (no boxing yet)
  List<Point3d> pts_list = new List<Point3d>(params_arr.Length);
  List<double> t_list = new List<double>(params_arr.Length);
  List<Vector3d> tan_list = new List<Vector3d>(params_arr.Length);

  for (int i = 0; i < params_arr.Length; i++)
  {
    double t = params_arr[i];
    Point3d pt = pts_arr[i];
    Vector3d tan = plan_local.TangentAt(t);
    tan.Unitize();

    pts_list.Add(pt);
    t_list.Add(t);
    tan_list.Add(tan);
  }

  // --- outputs ---
  P = (object)pts_list;
  T = (object)t_list;
  N = (object)tan_list;
}
}
