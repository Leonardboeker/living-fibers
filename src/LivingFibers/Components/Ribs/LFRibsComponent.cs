using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Ribs
{
    public class LFRibsComponent : GH_Component
    {
        public LFRibsComponent()
            : base("Living Fibers Vertical Ribs", "LF Ribs",
                "3-point NURBS ribs that rise from each base station and cantilever along the perpendicular to the base.",
                "Living Fibers", "02 | Ribs")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Base Points", "P", "Base stations from base_curve.", GH_ParamAccess.list);
            pManager.AddVectorParameter("Base Tangents", "T", "Unit base tangents at each base station.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Height", "H", "Rib height in +Z.", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("Bend A", "A", "Horizontal bend offset at the top (corresponds to user's slider A).", GH_ParamAccess.item, 1.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Ribs", "R", "One degree-2 NURBS rib per base station.", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<Point3d> basePoints = new List<Point3d>();
            List<Vector3d> baseTangents = new List<Vector3d>();
            double height = 0.0;
            double bendA = 0.0;

            if (!DA.GetDataList(0, basePoints)) return;
            if (!DA.GetDataList(1, baseTangents)) return;
            if (!DA.GetData(2, ref height)) return;
            if (!DA.GetData(3, ref bendA)) return;

            // Defaults FIRST
            List<Curve> ribs = new List<Curve>();

            // Guards
            if (basePoints == null || basePoints.Count == 0) { DA.SetDataList(0, ribs); return; }
            if (baseTangents == null || baseTangents.Count != basePoints.Count) { DA.SetDataList(0, ribs); return; }
            if (double.IsNaN(height) || double.IsInfinity(height)) height = 0.0;
            if (double.IsNaN(bendA) || double.IsInfinity(bendA)) bendA = 0.0;

            Vector3d worldZ = Vector3d.ZAxis;
            List<Curve> result = new List<Curve>();

            for (int i = 0; i < basePoints.Count; i++)
            {
                Point3d basePt = basePoints[i];
                Vector3d tan = baseTangents[i];
                if (tan.Length < 1e-12) tan = Vector3d.YAxis; else tan.Unitize();

                // perpBase = inward radial perpendicular to base tangent in horizontal plane.
                // For straight Y base: perpBase = (1, 0, 0). For circular base: rotates with tangent.
                // worldZ x tan gives a horizontal perpendicular vector by right-hand rule.
                Vector3d perpBase = Vector3d.CrossProduct(worldZ, tan);
                if (perpBase.Length < 1e-12) perpBase = Vector3d.XAxis; else perpBase.Unitize();

                Point3d p0 = basePt;
                Point3d p1 = basePt + worldZ * height;
                Point3d p2 = p1 + perpBase * bendA;

                // Degree-2 NURBS through 3 control points (matches user's native Curve component)
                List<Point3d> ctrl = new List<Point3d>();
                ctrl.Add(p0);
                ctrl.Add(p1);
                ctrl.Add(p2);

                // NurbsCurve.Create takes control points and a degree; deg=2 with 3 cps gives
                // a single Bezier-arc-like rib that matches the visual we saw in the user's GH.
                NurbsCurve rib = NurbsCurve.Create(false, 2, ctrl);
                if (rib != null) result.Add(rib);
            }

            ribs = result;

            DA.SetDataList(0, ribs);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Ribs");

        public override Guid ComponentGuid => new Guid("aa000002-2222-4222-8222-200000000002");
    }
}
