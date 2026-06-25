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
    public class LFStationsComponent : GH_Component
    {
        public LFStationsComponent()
            : base("Living Fibers Rib Stations", "LF Stations",
                "Samples each rib into S+1 stations. Outputs station points, rib tangents and t-parameters as data trees.",
                "Living Fibers", "02 | Ribs")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Ribs", "R", "Input rib curves.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Station Count", "S", "Number of intervals per rib (S+1 points).", GH_ParamAccess.item, 10);
            pManager.AddIntegerParameter("Reveal Station Count", "K", "Reveal first K stations per rib. -1 = all, 0 = none.", GH_ParamAccess.item, -1);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Station points per rib (tree, path {i}).", GH_ParamAccess.tree);
            pManager.AddVectorParameter("Rib Tangents", "T", "Unit tangents at each station (tree, path {i}).", GH_ParamAccess.tree);
            pManager.AddNumberParameter("t Params", "t", "Normalized 0..1 parameters per station (tree, path {i}).", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<Curve> ribs = new List<Curve>();
            int stationCount = 10;
            int revealStationCount = -1;

            if (!DA.GetDataList(0, ribs)) return;
            DA.GetData(1, ref stationCount);
            DA.GetData(2, ref revealStationCount);

            DataTree<Point3d> outPts = new DataTree<Point3d>();
            DataTree<Vector3d> outTan = new DataTree<Vector3d>();
            DataTree<double> outT = new DataTree<double>();

            if (ribs == null || ribs.Count == 0)
            {
                DA.SetDataTree(0, outPts);
                DA.SetDataTree(1, outTan);
                DA.SetDataTree(2, outT);
                return;
            }
            if (stationCount < 1) stationCount = 1;

            int S = stationCount;
            int totalPts = S + 1;
            int K = revealStationCount;
            if (K < 0 || K > totalPts) K = totalPts;

            for (int i = 0; i < ribs.Count; i++)
            {
                Curve rib = ribs[i];
                GH_Path path = new GH_Path(i);
                List<Point3d> bPts = new List<Point3d>();
                List<Vector3d> bTan = new List<Vector3d>();
                List<double> bT = new List<double>();

                if (rib == null || K == 0)
                {
                    outPts.AddRange(bPts, path);
                    outTan.AddRange(bTan, path);
                    outT.AddRange(bT, path);
                    continue;
                }

                Interval dom = rib.Domain;
                int emit = Math.Min(K, totalPts);
                for (int j = 0; j < emit; j++)
                {
                    double t01 = (double)j / (double)S;
                    if (double.IsNaN(t01) || double.IsInfinity(t01)) t01 = 0.0;
                    double p = dom.ParameterAt(t01);
                    Point3d pt = rib.PointAt(p);
                    Vector3d tg = rib.TangentAt(p);
                    if (tg.Length < 1e-12) tg = Vector3d.ZAxis; else tg.Unitize();

                    bPts.Add(pt);
                    bTan.Add(tg);
                    bT.Add(t01);
                }

                outPts.AddRange(bPts, path);
                outTan.AddRange(bTan, path);
                outT.AddRange(bT, path);
            }

            DA.SetDataTree(0, outPts);
            DA.SetDataTree(1, outTan);
            DA.SetDataTree(2, outT);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Stations");

        public override Guid ComponentGuid => new Guid("aa000003-3333-4333-8333-300000000003");
    }
}
