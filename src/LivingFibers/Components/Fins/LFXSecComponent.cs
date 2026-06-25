using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Fins
{
    public class LFXSecComponent : GH_Component
    {
        public LFXSecComponent()
            : base("Living Fibers Cross-Section Waves", "LF XSec",
                "Wavy cross-section curves with local-frame bulge and rib-spacing-aware length plus phase-flip interlock.",
                "Living Fibers", "04 | Fins")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("points", "P", "Station points {i}", GH_ParamAccess.tree);
            pManager.AddGenericParameter("ribTangents", "rT", "Rib unit tangents {i}", GH_ParamAccess.tree);
            pManager.AddGenericParameter("crossDirs", "cD", "Unit cross directions {i}", GH_ParamAccess.tree);
            pManager.AddGenericParameter("tParams", "tP", "0..1 along rib {i} (kept for API symmetry)", GH_ParamAccess.tree);
            pManager.AddIntegerParameter("divCount", "div", "Sub-points across each section", GH_ParamAccess.item, 8);
            pManager.AddNumberParameter("LminRatio", "Lmin", "Min cross-section length / spacing (0..2)", GH_ParamAccess.item, 0.5);
            pManager.AddNumberParameter("LmaxRatio", "Lmax", "Max cross-section length / spacing (0..2)", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("frequency", "f", "Sine cycles along rib (length modulation)", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("phase", "ph", "Global phase (radians)", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("bulgeAmp", "bA", "Max perp displacement (mm or spacing-units)", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("bulgeFreq", "bF", "Sine cycles across each section", GH_ParamAccess.item, 1.0);
            pManager.AddNumberParameter("bulgePhase", "bP", "Bulge phase offset", GH_ParamAccess.item, 0.0);
            pManager.AddBooleanParameter("flipAlternate", "flip", "Pi phase shift on odd-index ribs", GH_ParamAccess.item, true);
            pManager.AddBooleanParameter("bulgeAmpScale", "bAS", "If true, bulgeAmp scales with local spacing too", GH_ParamAccess.item, false);
            pManager.AddBooleanParameter("closedBase", "cl", "If true, wrap last rib to rib 0 for neighbor distance", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("curves", "C", "Cross-section curves", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // Read tree inputs
            GH_Structure<IGH_Goo> pointsTree;
            GH_Structure<IGH_Goo> ribTangentsTree;
            GH_Structure<IGH_Goo> crossDirsTree;
            GH_Structure<IGH_Goo> tParamsTree;
            DA.GetDataTree(0, out pointsTree);
            DA.GetDataTree(1, out ribTangentsTree);
            DA.GetDataTree(2, out crossDirsTree);
            DA.GetDataTree(3, out tParamsTree);

            // Convert to DataTree<object>
            DataTree<object> points = ToObjectTree(pointsTree);
            DataTree<object> ribTangents = ToObjectTree(ribTangentsTree);
            DataTree<object> crossDirs = ToObjectTree(crossDirsTree);
            DataTree<object> tParams = ToObjectTree(tParamsTree);

            int divCount = 0;
            double LminRatio = 0.0;
            double LmaxRatio = 0.0;
            double frequency = 0.0;
            double phase = 0.0;
            double bulgeAmp = 0.0;
            double bulgeFreq = 0.0;
            double bulgePhase = 0.0;
            bool flipAlternate = false;
            bool bulgeAmpScale = false;
            bool closedBase = false;

            if (!DA.GetData(4, ref divCount)) return;
            if (!DA.GetData(5, ref LminRatio)) return;
            if (!DA.GetData(6, ref LmaxRatio)) return;
            if (!DA.GetData(7, ref frequency)) return;
            if (!DA.GetData(8, ref phase)) return;
            if (!DA.GetData(9, ref bulgeAmp)) return;
            if (!DA.GetData(10, ref bulgeFreq)) return;
            if (!DA.GetData(11, ref bulgePhase)) return;
            if (!DA.GetData(12, ref flipAlternate)) return;
            if (!DA.GetData(13, ref bulgeAmpScale)) return;
            if (!DA.GetData(14, ref closedBase)) return;

            DataTree<Curve> result = new DataTree<Curve>();

            if (points == null || points.BranchCount < 2) { DA.SetDataTree(0, result); return; }
            if (crossDirs == null || crossDirs.BranchCount != points.BranchCount) { DA.SetDataTree(0, result); return; }
            if (divCount < 2) divCount = 2;
            int nPts = divCount + 1;

            if (double.IsNaN(LminRatio) || double.IsInfinity(LminRatio)) LminRatio = 0.0;
            if (double.IsNaN(LmaxRatio) || double.IsInfinity(LmaxRatio)) LmaxRatio = 0.0;
            if (LmaxRatio < LminRatio) { double tmp = LminRatio; LminRatio = LmaxRatio; LmaxRatio = tmp; }
            if (double.IsNaN(frequency) || double.IsInfinity(frequency)) frequency = 0.0;
            if (double.IsNaN(phase) || double.IsInfinity(phase)) phase = 0.0;
            if (double.IsNaN(bulgeAmp) || double.IsInfinity(bulgeAmp)) bulgeAmp = 0.0;
            if (double.IsNaN(bulgeFreq) || double.IsInfinity(bulgeFreq)) bulgeFreq = 0.0;
            if (double.IsNaN(bulgePhase) || double.IsInfinity(bulgePhase)) bulgePhase = 0.0;

            Vector3d worldZ = Vector3d.ZAxis;
            double twoPi = 2.0 * Math.PI;
            int R = points.BranchCount;

            // Pre-pass: collect raw Point3d arrays per rib for fast neighbor lookup
            Point3d[][] grid = new Point3d[R][];
            int[] sizes = new int[R];
            for (int bi = 0; bi < R; bi++)
            {
                List<object> pts = points.Branch(bi);
                grid[bi] = new Point3d[pts.Count];
                sizes[bi] = pts.Count;
                for (int j = 0; j < pts.Count; j++)
                {
                    Point3d p = Point3d.Origin;
                    GH_Convert.ToPoint3d(pts[j], ref p, GH_Conversion.Both);
                    grid[bi][j] = p;
                }
            }

            for (int bi = 0; bi < R; bi++)
            {
                GH_Path path = points.Path(bi);
                List<object> rts = (ribTangents != null && bi < ribTangents.BranchCount) ? ribTangents.Branch(bi) : null;
                List<object> cds = crossDirs.Branch(bi);
                List<object> tps = (tParams != null && bi < tParams.BranchCount) ? tParams.Branch(bi) : null;

                bool flipThis = flipAlternate && ((bi % 2) == 1);
                double extraPhase = flipThis ? Math.PI : 0.0;

                int n = Math.Min(sizes[bi], cds.Count);

                for (int j = 0; j < n; j++)
                {
                    Point3d P = grid[bi][j];

                    // Neighbor lookup with optional wrap-around
                    int iPrev = bi - 1;
                    int iNext = bi + 1;
                    if (closedBase)
                    {
                        iPrev = (iPrev + R) % R;
                        iNext = iNext % R;
                    }
                    else
                    {
                        if (iPrev < 0) iPrev = bi + 1;            // fallback: use the same neighbor on both sides
                        if (iNext >= R) iNext = bi - 1;
                    }
                    double spacing = 0.0;
                    int spcCount = 0;
                    if (j < sizes[iPrev]) { spacing += P.DistanceTo(grid[iPrev][j]); spcCount++; }
                    if (j < sizes[iNext] && iNext != iPrev) { spacing += P.DistanceTo(grid[iNext][j]); spcCount++; }
                    if (spcCount > 0) spacing /= (double)spcCount;
                    if (spacing < 1e-9) spacing = 0.0;  // ribs collapsed -> section length 0

                    // Unwrap cross direction
                    Vector3d crossDir = Vector3d.YAxis;
                    Vector3d tmpV = Vector3d.Unset;
                    if (GH_Convert.ToVector3d(cds[j], ref tmpV, GH_Conversion.Both)) crossDir = tmpV;
                    if (crossDir.Length < 1e-12) crossDir = Vector3d.YAxis; else crossDir.Unitize();

                    // Rib tangent for perp axis
                    Vector3d ribTan = worldZ;
                    if (rts != null && j < rts.Count)
                    {
                        Vector3d tmpT = Vector3d.Unset;
                        if (GH_Convert.ToVector3d(rts[j], ref tmpT, GH_Conversion.Both)) ribTan = tmpT;
                    }
                    if (ribTan.Length < 1e-12) ribTan = worldZ; else ribTan.Unitize();

                    Vector3d perpDir = Vector3d.CrossProduct(ribTan, crossDir);
                    if (perpDir.Length < 1e-12) perpDir = Vector3d.CrossProduct(ribTan, worldZ);
                    if (perpDir.Length < 1e-12) perpDir = Vector3d.XAxis; else perpDir.Unitize();

                    // Read t for length sine
                    double tRib = 0.0;
                    if (tps != null && j < tps.Count)
                    {
                        double tmpTr = 0.0;
                        if (GH_Convert.ToDouble(tps[j], out tmpTr, GH_Conversion.Both)) tRib = tmpTr;
                    }
                    if (double.IsNaN(tRib) || double.IsInfinity(tRib)) tRib = 0.0;

                    // Length sine modulation in 0..1 ratio space
                    double arg = twoPi * frequency * tRib + phase + extraPhase;
                    double sLen = 0.5 + 0.5 * Math.Sin(arg);
                    double ratio = LminRatio + sLen * (LmaxRatio - LminRatio);

                    // Final absolute length = ratio * local spacing
                    double L_final = ratio * spacing;

                    // Bulge amplitude (optionally also spacing-scaled)
                    double bulge = bulgeAmpScale ? bulgeAmp * (spacing / 1000.0) : bulgeAmp;

                    // Build sub-points across the cross-section
                    List<Point3d> ctrl = new List<Point3d>();
                    for (int k = 0; k < nPts; k++)
                    {
                        double u = (nPts > 1) ? (double)k / (double)(nPts - 1) : 0.5;
                        double along = (u - 0.5) * L_final;
                        Point3d basePt = P + crossDir * along;

                        double bArg = twoPi * bulgeFreq * u + bulgePhase + extraPhase;
                        double sB = Math.Sin(bArg);
                        if (double.IsNaN(sB) || double.IsInfinity(sB)) sB = 0.0;
                        double off = bulge * sB;

                        double tipFade = Math.Sin(Math.PI * u);
                        off *= tipFade;

                        ctrl.Add(basePt + perpDir * off);
                    }

                    Curve sec = Curve.CreateInterpolatedCurve(ctrl, 3);
                    if (sec != null) result.Add(sec, path);
                }
            }

            DA.SetDataTree(0, result);
        }

        private static DataTree<object> ToObjectTree(GH_Structure<IGH_Goo> ghTree)
        {
            var data = new DataTree<object>();
            if (ghTree == null) return data;
            for (int i = 0; i < ghTree.PathCount; i++)
            {
                var path = ghTree.get_Path(i);
                var branch = ghTree.get_Branch(path);
                var items = new List<object>();
                if (branch != null)
                {
                    foreach (var item in branch) items.Add(item);
                }
                data.AddRange(items, path);
            }
            return data;
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_XSec");

        public override Guid ComponentGuid => new Guid("aa000005-5555-4555-8555-500000000005");
    }
}
