// lf_demo_curves_V1 -- emit three canonical demo plan curves
// Phase 02-01 / FORM-08 helper
//
// GH Inputs:
//   none (component takes no inputs; constants are hardcoded per CONTEXT.md Specifics)
// GH Outputs:
//   C_straight (Curve)  -- 3000mm straight line on world XY, from (0,0,0) to (3000,0,0)
//   C_s        (Curve)  -- S-curve degree-3 NurbsCurve through 4 control points
//   C_closed   (Curve)  -- half-circle ArcCurve, radius 1500mm, in world XY plane
//
// All units mm. All curves lie in world XY (Z=0) so Phase 2 wave-line components can extrude in +Z.
//
// Style: see docs/STYLE.md (ASCII only, ref object outputs, no inline-out-decls, no pattern matching).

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
private void RunScript(ref object C_straight, ref object C_s, ref object C_closed)
{
  // 1. Straight line 3000mm along +X
  LineCurve straight = new LineCurve(new Point3d(0, 0, 0), new Point3d(3000, 0, 0));

  // 2. S-curve via interpolated NurbsCurve through 4 control points
  Point3d[] s_pts = new Point3d[4];
  s_pts[0] = new Point3d(0, 0, 0);
  s_pts[1] = new Point3d(1000, 1000, 0);
  s_pts[2] = new Point3d(2000, -1000, 0);
  s_pts[3] = new Point3d(3000, 0, 0);
  Curve s_curve = Curve.CreateInterpolatedCurve(s_pts, 3);

  // 3. Half-circle, radius 1500mm, world XY plane, sweep PI rad
  Plane xy = new Plane(new Point3d(0, 0, 0), Vector3d.ZAxis);
  Arc half = new Arc(xy, 1500.0, Math.PI);
  ArcCurve half_curve = new ArcCurve(half);

  // --- outputs ---
  C_straight = (object)straight;
  C_s = (object)s_curve;
  C_closed = (object)half_curve;
}
}
