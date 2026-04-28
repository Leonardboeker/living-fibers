// lf_param_along_curve_V1 -- sample Graph-Mapper output along plan-curve t-domain, remap to mm
// Phase 02-01 / FORM-05 helper
//
// GH Inputs:
//   t_list      (List<double>) -- t parameters from lf_curve_divide_V1
//   gmap_values (List<double>) -- Graph-Mapper output, expected in [0,1]
//   target_min  (double)       -- output range minimum (mm)
//   target_max  (double)       -- output range maximum (mm)
// GH Outputs:
//   V (List<double>) -- remapped value per t, length = t_list.Count
//
// Sampling: gmap_values is sampled by index ratio (i / (t_list.Count - 1)) so the Graph-Mapper
// curve aligns with the plan-curve t domain regardless of gmap_values resolution.
// Linear interpolation between adjacent gmap_values samples.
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
private void RunScript(List<double> t_list, List<double> gmap_values, double target_min, double target_max, ref object V)
{
  // 1. Null / empty guards
  if (t_list == null || gmap_values == null) { V = null; return; }
  if (t_list.Count == 0 || gmap_values.Count == 0) { V = null; return; }

  // 2. Build typed result list
  List<double> result = new List<double>(t_list.Count);

  int n = t_list.Count;
  int gn = gmap_values.Count;
  double range = target_max - target_min;

  for (int i = 0; i < n; i++)
  {
    // Index ratio in [0,1] (avoid div-by-zero on n==1)
    double u;
    if (n == 1) { u = 0.0; }
    else { u = ((double)i) / ((double)(n - 1)); }

    // Map u to a fractional index into gmap_values
    double f = u * (double)(gn - 1);
    int i0 = (int)Math.Floor(f);
    if (i0 < 0) { i0 = 0; }
    if (i0 > gn - 1) { i0 = gn - 1; }
    int i1 = i0 + 1;
    if (i1 > gn - 1) { i1 = gn - 1; }
    double frac = f - (double)i0;

    // Linear interpolation between adjacent Graph-Mapper samples (still in [0,1])
    double g = gmap_values[i0] * (1.0 - frac) + gmap_values[i1] * frac;

    // Explicit Remap: [0,1] -> [target_min, target_max] in mm (Pitfall #7)
    double v = target_min + g * range;

    result.Add(v);
  }

  // --- outputs ---
  V = (object)result;
}
}
