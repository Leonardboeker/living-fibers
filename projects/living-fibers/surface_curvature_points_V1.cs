// Script: Surface Curvature Points V1
// Sample-grid curvature analysis. Outputs points + normalized t-values for
// pairing with the Grasshopper Gradient component.
//
// Inputs:
//   srf     -> Brep (Item)   -- surface to analyse
//   u_count -> int  (Item)   -- U samples (default 20)
//   v_count -> int  (Item)   -- V samples (default 20)
//   mode    -> int  (Item)   -- 0=linear, 1=sqrt, 2=log (default 1)
//                              wire a Value List for "Linear=0 / Sqrt=1 / Log=2"
//
// Outputs:
//   pts     -> List<Point3d> -- sample points on the surface
//   t       -> List<double>  -- normalized curvature in [0..1], one per point.
//                              Plug directly into a Gradient component's t input.
//   vals    -> List<double>  -- raw |Mean curvature| per point (un-normalized)
//   val_min -> double        -- raw min
//   val_max -> double        -- raw max
//
// Typical wiring:
//   srf, u_count, v_count, mode -> THIS
//   pts                  -> Custom Preview (S)
//   t  -> Gradient (t),  Gradient (col) -> Custom Preview (C)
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
  private void RunScript(
    Brep srf,
    int u_count,
    int v_count,
    int mode,
    ref object pts,
    ref object t,
    ref object vals,
    ref object val_min,
    ref object val_max)
  {
    // Defaults
    pts = null; t = null; vals = null;
    val_min = 0.0; val_max = 0.0;

    // Guards
    if (srf == null)
    {
      this.Component.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No surface connected");
      return;
    }
    if (u_count < 2) u_count = 20;
    if (v_count < 2) v_count = 20;
    if (mode < 0 || mode > 2) mode = 1;

    // Reparametrize to [0..1] x [0..1]
    Surface s = srf.Faces[0].ToNurbsSurface();
    s.SetDomain(0, new Interval(0.0, 1.0));
    s.SetDomain(1, new Interval(0.0, 1.0));

    int total = u_count * v_count;
    List<Point3d> out_pts = new List<Point3d>(total);
    double[] raw = new double[total];

    double raw_min = double.MaxValue;
    double raw_max = double.MinValue;

    int k = 0;
    for (int i = 0; i < u_count; i++)
    {
      double u = ((double)i) / ((double)(u_count - 1));
      for (int j = 0; j < v_count; j++)
      {
        double v = ((double)j) / ((double)(v_count - 1));

        Point3d p = s.PointAt(u, v);
        out_pts.Add(p);

        double mean_abs = 0.0;
        SurfaceCurvature sc = s.CurvatureAt(u, v);
        if (sc != null) mean_abs = Math.Abs(sc.Mean);

        raw[k] = mean_abs;
        if (mean_abs < raw_min) raw_min = mean_abs;
        if (mean_abs > raw_max) raw_max = mean_abs;
        k++;
      }
    }

    // Apply remap mode
    double[] remap = new double[total];
    double rem_min = double.MaxValue;
    double rem_max = double.MinValue;
    for (int i = 0; i < total; i++)
    {
      double r;
      if (mode == 1) r = Math.Sqrt(raw[i]);
      else if (mode == 2) r = Math.Log(raw[i] + 1.0);
      else r = raw[i];

      remap[i] = r;
      if (r < rem_min) rem_min = r;
      if (r > rem_max) rem_max = r;
    }

    // Normalize remapped to [0..1]
    double rem_range = rem_max - rem_min;
    List<double> t_list = new List<double>(total);
    for (int i = 0; i < total; i++)
    {
      double tv = (rem_range < 1e-12) ? 0.5 : (remap[i] - rem_min) / rem_range;
      if (tv < 0.0) tv = 0.0;
      if (tv > 1.0) tv = 1.0;
      t_list.Add(tv);
    }

    // Raw vals as List for downstream use
    List<double> raw_list = new List<double>(total);
    for (int i = 0; i < total; i++) raw_list.Add(raw[i]);

    // --- outputs ---
    pts = (object)out_pts;
    t = (object)t_list;
    vals = (object)raw_list;
    val_min = (object)raw_min;
    val_max = (object)raw_max;
  }
}
