using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Animation
{
    public class LFGateComponent : GH_Component
    {
        public LFGateComponent()
            : base("Living Fibers Preview Gate", "LF Gate",
                "Pass-through gate that emits the data tree while T is below the threshold and an empty tree above it.",
                "Living Fibers", "06 | Animation")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Data", "D", "Input data tree to gate", GH_ParamAccess.tree);
            pManager.AddNumberParameter("T", "T", "Master time", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("Threshold", "Th", "Emit data while T < threshold (default 0.5 = loft point)", GH_ParamAccess.item, 0.5);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Gated", "G", "Gated data tree (empty when T >= threshold)", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // Read inputs
            GH_Structure<IGH_Goo> ghTree;
            if (!DA.GetDataTree(0, out ghTree)) return;

            double T = 0.0;
            double threshold = 0.5;
            DA.GetData(1, ref T);
            DA.GetData(2, ref threshold);

            // Convert incoming GH_Structure to DataTree<object> (matches original signature)
            DataTree<object> data = new DataTree<object>();
            for (int i = 0; i < ghTree.PathCount; i++)
            {
                var path = ghTree.get_Path(i);
                var branch = ghTree.get_Branch(path);
                var items = new List<object>();
                foreach (var item in branch) items.Add(item);
                data.AddRange(items, path);
            }

            // --- Original RunScript body (verbatim logic) ---
            DataTree<object> outTree = new DataTree<object>();
            object gated = outTree;

            if (double.IsNaN(T) || double.IsInfinity(T)) T = 0.0;
            if (double.IsNaN(threshold) || double.IsInfinity(threshold)) threshold = 0.5;
            if (T >= threshold)
            {
                DA.SetDataTree(0, outTree);
                return;
            }
            if (data == null || data.BranchCount == 0)
            {
                DA.SetDataTree(0, outTree);
                return;
            }

            for (int i = 0; i < data.BranchCount; i++)
            {
                GH_Path path = data.Path(i);
                List<object> branch = data.Branch(i);
                outTree.AddRange(branch, path);
            }
            gated = outTree;
            // --- End original RunScript body ---

            DA.SetDataTree(0, outTree);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Gate");

        public override Guid ComponentGuid => new Guid("aa00000a-aaaa-4aaa-8aaa-a0000000000a");
    }
}
