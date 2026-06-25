using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Base
{
    public class LFBaseCurveComponent : GH_Component
    {
        public LFBaseCurveComponent()
            : base("Living Fibers Base Curve", "LF Base",
                "Plan curve that morphs from straight line to closed circle, with sampled stations and tangents.",
                "Living Fibers", "01 | Curve")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("Length", "L", "Total arc length of spine", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("Bend", "B", "0..1, 0 = straight Y line, 1 = closed circle", GH_ParamAccess.item, 0.0);
            pManager.AddIntegerParameter("DivCount", "D", "Max number of base stations", GH_ParamAccess.item, 32);
            pManager.AddIntegerParameter("RevealCount", "R", "If >= 0 and < divCount, clip output to first N stations", GH_ParamAccess.item, -1);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("BaseCurve", "C", "Base spine curve", GH_ParamAccess.item);
            pManager.AddPointParameter("BasePoints", "P", "Sampled station points", GH_ParamAccess.list);
            pManager.AddVectorParameter("BaseTangents", "T", "Tangents at sampled stations", GH_ParamAccess.list);
            pManager.AddBooleanParameter("IsClosed", "Cl", "True if curve is closed", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            double length = 0.0;
            double bend01 = 0.0;
            int divCount = 2;
            int revealCount = -1;

            if (!DA.GetData(0, ref length)) return;
            if (!DA.GetData(1, ref bend01)) return;
            if (!DA.GetData(2, ref divCount)) return;
            if (!DA.GetData(3, ref revealCount)) return;

            Rhino.Geometry.Curve baseCurve = null;
            List<Point3d> basePoints = new List<Point3d>();
            List<Vector3d> baseTangents = new List<Vector3d>();
            bool isClosed = false;

            if (double.IsNaN(length) || double.IsInfinity(length) || length <= 1e-9)
            {
                DA.SetData(0, baseCurve);
                DA.SetDataList(1, basePoints);
                DA.SetDataList(2, baseTangents);
                DA.SetData(3, isClosed);
                return;
            }
            if (double.IsNaN(bend01) || double.IsInfinity(bend01)) bend01 = 0.0;
            if (bend01 < 0.0) bend01 = 0.0;
            if (bend01 > 1.0) bend01 = 1.0;
            if (divCount < 2) divCount = 2;

            double theta = bend01 * 2.0 * Math.PI;
            bool closed = bend01 >= 1.0 - 1e-9;

            List<Point3d> dense = new List<Point3d>();
            int denseN = Math.Max(divCount * 4, 32);

            if (Math.Abs(theta) < 1e-6)
            {
                for (int i = 0; i <= denseN; i++)
                {
                    double t = (double)i / (double)denseN;
                    dense.Add(new Point3d(0.0, t * length, 0.0));
                }
                closed = false;
            }
            else
            {
                double R = length / theta;
                if (double.IsNaN(R) || double.IsInfinity(R))
                {
                    DA.SetData(0, baseCurve);
                    DA.SetDataList(1, basePoints);
                    DA.SetDataList(2, baseTangents);
                    DA.SetData(3, isClosed);
                    return;
                }
                for (int i = 0; i <= denseN; i++)
                {
                    double t = (double)i / (double)denseN;
                    double a = t * theta;
                    double x = -R * (1.0 - Math.Cos(a));
                    double y = R * Math.Sin(a);
                    dense.Add(new Point3d(x, y, 0.0));
                }
                if (closed)
                {
                    dense[dense.Count - 1] = dense[0];
                }
            }

            Rhino.Geometry.Curve crv = Rhino.Geometry.Curve.CreateInterpolatedCurve(dense, 3);
            if (crv == null)
            {
                DA.SetData(0, baseCurve);
                DA.SetDataList(1, basePoints);
                DA.SetDataList(2, baseTangents);
                DA.SetData(3, isClosed);
                return;
            }
            if (closed && !crv.IsClosed) crv.MakeClosed(RhinoMath.ZeroTolerance);

            int stationN = closed ? divCount : divCount + 1;
            double[] tParams = crv.DivideByCount(divCount, true);
            List<Point3d> pts = new List<Point3d>();
            List<Vector3d> tans = new List<Vector3d>();

            if (tParams == null || tParams.Length == 0)
            {
                Interval dom = crv.Domain;
                for (int i = 0; i < stationN; i++)
                {
                    double u = (double)i / (double)divCount;
                    double p = dom.ParameterAt(u);
                    pts.Add(crv.PointAt(p));
                    Vector3d tg = crv.TangentAt(p);
                    if (tg.Length < 1e-12) tg = Vector3d.YAxis; else tg.Unitize();
                    tans.Add(tg);
                }
            }
            else
            {
                int take = tParams.Length;
                for (int i = 0; i < take; i++)
                {
                    if (closed && i >= stationN) break;
                    double p = tParams[i];
                    pts.Add(crv.PointAt(p));
                    Vector3d tg = crv.TangentAt(p);
                    if (tg.Length < 1e-12) tg = Vector3d.YAxis; else tg.Unitize();
                    tans.Add(tg);
                }
                if (!closed && pts.Count < divCount + 1)
                {
                    Interval dom = crv.Domain;
                    pts.Clear(); tans.Clear();
                    for (int i = 0; i <= divCount; i++)
                    {
                        double u = (double)i / (double)divCount;
                        double p = dom.ParameterAt(u);
                        pts.Add(crv.PointAt(p));
                        Vector3d tg = crv.TangentAt(p);
                        if (tg.Length < 1e-12) tg = Vector3d.YAxis; else tg.Unitize();
                        tans.Add(tg);
                    }
                }
            }

            // Apply revealCount clip if requested
            if (revealCount >= 0 && revealCount < pts.Count)
            {
                pts = pts.GetRange(0, revealCount);
                tans = tans.GetRange(0, revealCount);
            }

            baseCurve = crv;
            basePoints = pts;
            baseTangents = tans;
            isClosed = crv.IsClosed;

            DA.SetData(0, baseCurve);
            DA.SetDataList(1, basePoints);
            DA.SetDataList(2, baseTangents);
            DA.SetData(3, isClosed);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Base");

        public override Guid ComponentGuid => new Guid("aa000001-1111-4111-8111-100000000001");
    }
}
