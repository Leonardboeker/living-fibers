// lf_wave_line_V1 -- vertical sine-modulated wave PolyLineCurve per sample point
// Phase 02-02 / FORM-03
//
// GH Inputs:
//   sample_pts (List<Point3d>)  -- anchor points on plan curve (from lf_curve_divide_V1.P)
//   tangents   (List<Vector3d>) -- unit tangents per sample (from lf_curve_divide_V1.N)
//   t_list     (List<double>)   -- t-parameter per sample (from lf_curve_divide_V1.T)
//   heights    (List<double>)   -- Z-height per sample in mm (from lf_param_along_curve_V1.V)
//   amps       (List<double>)   -- sine amplitude per sample in mm
//   freq       (double)         -- sine frequency cycles over one full wave-line height (default 31)
//   z_steps    (int)            -- vertical subdivisions per wave-line (default 40, must be >= 2*freq Nyquist)
// GH Outputs:
//   W (List<PolylineCurve>)     -- one wave PolyLineCurve per sample, all built same direction (climbing +Z)
//
// Construction:
//   For each sample i:
//     For z = 0..z_steps:
//       t_norm  = z / z_steps   in [0,1]
//       z_world = sample_pts[i].Z + heights[i] * t_norm
//       y_off   = amps[i] * sin(2*PI * freq * t_norm)   // displaced perpendicular to plan-curve tangent at sample
//   All wave lines start at the lower end (z_world = sample_pts[i].Z) and end at sample.Z + heights[i].
//   Seam direction is identical for every wave -> Pitfall #4 alignment by construction.
//
// ASCII only. ref object outputs. No inline-out-decls. No pattern matching. No while.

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
private void RunScript(List<Point3d> sample_pts, List<Vector3d> tangents, List<double> t_list, List<double> heights, List<double> amps, double freq, int z_steps, ref object W)
{
  // 1. Null / length / range guards
  if (sample_pts == null || tangents == null || t_list == null || heights == null || amps == null) { W = null; return; }
  int n = sample_pts.Count;
  if (n == 0 || tangents.Count != n || t_list.Count != n || heights.Count != n || amps.Count != n) { W = null; return; }
  if (z_steps < 2) { W = null; return; }
  if (freq <= 0.0) { W = null; return; }

  List<PolylineCurve> result = new List<PolylineCurve>(n);

  for (int i = 0; i < n; i++)
  {
    Point3d anchor = sample_pts[i];
    Vector3d tan = tangents[i];
    tan.Unitize();

    // Perpendicular axis for sine displacement: rotate tan 90deg around world Z
    Vector3d perp = new Vector3d(-tan.Y, tan.X, 0.0);
    perp.Unitize();

    double h = heights[i];
    double a = amps[i];

    List<Point3d> pts = new List<Point3d>(z_steps + 1);
    for (int z = 0; z <= z_steps; z++)
    {
      double t_norm = ((double)z) / ((double)z_steps);
      double y_off = a * Math.Sin(2.0 * Math.PI * freq * t_norm);
      Point3d p = new Point3d(
        anchor.X + perp.X * y_off,
        anchor.Y + perp.Y * y_off,
        anchor.Z + h * t_norm);
      pts.Add(p);
    }

    PolylineCurve plc = new PolylineCurve(pts);
    result.Add(plc);
  }

  // --- outputs ---
  W = (object)result;
}
}
