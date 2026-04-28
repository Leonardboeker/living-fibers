using System;
using Rhino.Geometry;

public class Script_Instance
{
  private void RunScript(Curve plan, ref object A)
  {
    if (plan == null) { A = null; return; }
    Point3d start = plan.PointAtStart;
    A = (object)start;
  }
}
