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
    public class LFFinsComponent : GH_Component
    {
        public LFFinsComponent()
            : base("Living Fibers Fin Lofts", "LF Fins",
                "Lofts each rib's stack of cross-section curves into one interlocking ribbon Brep, gated by rebuild toggle.",
                "Living Fibers", "04 | Fins")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Section Curves", "S", "Per-rib branches of cross-section curves (one branch per rib)", GH_ParamAccess.tree);
            pManager.AddBooleanParameter("Rebuild", "R", "Data dam; false => skip", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Fins", "F", "One fin Brep per rib (one per input branch)", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            GH_Structure<IGH_Goo> ghTree;
            if (!DA.GetDataTree(0, out ghTree)) return;

            bool rebuild = false;
            if (!DA.GetData(1, ref rebuild)) return;

            // Convert ghTree to DataTree<object>
            DataTree<object> sectionCurves = new DataTree<object>();
            for (int p = 0; p < ghTree.PathCount; p++)
            {
                GH_Path path = ghTree.get_Path(p);
                var branch = ghTree.get_Branch(path);
                List<object> items = new List<object>();
                foreach (var item in branch) items.Add(item);
                sectionCurves.AddRange(items, path);
            }

            List<Brep> result = new List<Brep>();

            if (!rebuild)
            {
                DA.SetDataList(0, result);
                return;
            }
            if (sectionCurves == null || sectionCurves.BranchCount == 0)
            {
                DA.SetDataList(0, result);
                return;
            }

            for (int i = 0; i < sectionCurves.BranchCount; i++)
            {
                List<object> branch = sectionCurves.Branch(i);
                List<Curve> crvs = new List<Curve>();
                for (int j = 0; j < branch.Count; j++)
                {
                    Curve c = null;
                    if (GH_Convert.ToCurve(branch[j], ref c, GH_Conversion.Both) && c != null)
                    {
                        crvs.Add(c);
                    }
                }
                if (crvs.Count < 2)
                {
                    AddRuntimeMessage(
                      GH_RuntimeMessageLevel.Warning,
                      "Rib " + i + " has <2 valid section curves, skipped");
                    continue;
                }
                Brep[] res = Brep.CreateFromLoft(
                  crvs, Point3d.Unset, Point3d.Unset, LoftType.Normal, false);
                if (res != null)
                {
                    for (int k = 0; k < res.Length; k++)
                    {
                        if (res[k] != null) result.Add(res[k]);
                    }
                }
            }

            DA.SetDataList(0, result);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Fins");

        public override Guid ComponentGuid => new Guid("aa000006-6666-4666-8666-600000000006");
    }
}
