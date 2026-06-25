using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Frames
{
    public class LFCrossDirComponent : GH_Component
    {
        public LFCrossDirComponent()
            : base("Living Fibers Cross Direction", "LF CrossDir",
                "Per-station unit cross direction perpendicular to the rib and aligned to the base tangent (Gram-Schmidt).",
                "Living Fibers", "03 | Frames")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Points", "P", "Station points {i}", GH_ParamAccess.tree);
            pManager.AddGenericParameter("Rib Tangents", "T", "Rib unit tangents {i}", GH_ParamAccess.tree);
            pManager.AddCurveParameter("Base Curve", "B", "Spine curve for ClosestPoint / TangentAt", GH_ParamAccess.item);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddVectorParameter("Cross Dirs", "C", "Unit cross directions {i}", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // Inputs
            GH_Structure<IGH_Goo> ghPoints;
            GH_Structure<IGH_Goo> ghTangents;
            Curve baseCurve = null;

            if (!DA.GetDataTree(0, out ghPoints)) return;
            if (!DA.GetDataTree(1, out ghTangents)) return;
            if (!DA.GetData(2, ref baseCurve)) return;

            // Convert input trees to DataTree<object>
            DataTree<object> points = new DataTree<object>();
            for (int i = 0; i < ghPoints.PathCount; i++)
            {
                var path = ghPoints.get_Path(i);
                var branch = ghPoints.get_Branch(path);
                var items = new List<object>();
                foreach (var item in branch) items.Add(item);
                points.AddRange(items, path);
            }

            DataTree<object> ribTangents = new DataTree<object>();
            for (int i = 0; i < ghTangents.PathCount; i++)
            {
                var path = ghTangents.get_Path(i);
                var branch = ghTangents.get_Branch(path);
                var items = new List<object>();
                foreach (var item in branch) items.Add(item);
                ribTangents.AddRange(items, path);
            }

            // Original RunScript body
            DataTree<Vector3d> outDirs = new DataTree<Vector3d>();

            if (points == null || points.BranchCount == 0)
            {
                DA.SetDataTree(0, outDirs);
                return;
            }
            if (ribTangents == null || ribTangents.BranchCount != points.BranchCount)
            {
                DA.SetDataTree(0, outDirs);
                return;
            }
            if (baseCurve == null)
            {
                DA.SetDataTree(0, outDirs);
                return;
            }

            Vector3d worldZ = Vector3d.ZAxis;

            for (int i = 0; i < points.BranchCount; i++)
            {
                GH_Path path = points.Path(i);
                List<object> bPts = points.Branch(i);
                List<object> bTan = ribTangents.Branch(i);

                int n = Math.Min(bPts.Count, bTan.Count);
                List<Vector3d> outBranch = new List<Vector3d>();

                for (int j = 0; j < n; j++)
                {
                    // Robust unwrap via GH_Convert
                    Point3d station = Point3d.Origin;
                    if (!GH_Convert.ToPoint3d(bPts[j], ref station, GH_Conversion.Both))
                    {
                        outBranch.Add(Vector3d.YAxis);
                        continue;
                    }

                    Vector3d T = Vector3d.ZAxis;
                    Vector3d tmpT = Vector3d.Unset;
                    if (GH_Convert.ToVector3d(bTan[j], ref tmpT, GH_Conversion.Both)) T = tmpT;
                    if (T.Length < 1e-12) T = Vector3d.ZAxis; else T.Unitize();

                    // Base tangent at the closest point on the spine
                    double cp;
                    Vector3d crossDir;
                    if (baseCurve.ClosestPoint(station, out cp))
                    {
                        Vector3d B = baseCurve.TangentAt(cp);
                        if (B.Length < 1e-12) B = Vector3d.YAxis; else B.Unitize();

                        // Gram-Schmidt: remove the T component from B
                        double dot = B * T;
                        crossDir = B - dot * T;
                    }
                    else
                    {
                        crossDir = Vector3d.YAxis;
                    }

                    // Geometry-aware fallback when projection degenerates:
                    // radial outward = WorldZ x T, perpendicular to T by construction.
                    if (crossDir.Length < 1e-9)
                    {
                        crossDir = Vector3d.CrossProduct(worldZ, T);
                        if (crossDir.Length < 1e-9) crossDir = Vector3d.YAxis;
                    }

                    crossDir.Unitize();
                    outBranch.Add(crossDir);
                }

                outDirs.AddRange(outBranch, path);
            }

            DA.SetDataTree(0, outDirs);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_CrossDir");

        public override Guid ComponentGuid => new Guid("aa000004-4444-4444-8444-400000000004");
    }
}
