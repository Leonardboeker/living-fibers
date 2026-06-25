using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Display;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Animation
{
    public class LFIsoCamComponent : GH_Component
    {
        public LFIsoCamComponent()
            : base("Living Fibers Iso Camera", "LF IsoCam",
                "Auto-framing isometric camera that tracks the structure's bbox and centroid as it morphs.",
                "Living Fibers", "06 | Animation")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Base Points", "basePoints", "Base points of the structure used for bbox tracking", GH_ParamAccess.list);
            pManager.AddNumberParameter("Rib Height", "ribHeight", "Rib height added in +Z to bbox", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("Margin", "margin", "Extra padding around bbox, in mm", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("Elevation", "elevationDeg", "Camera elevation angle in degrees", GH_ParamAccess.item, 35.264);
            pManager.AddNumberParameter("Azimuth", "azimuthDeg", "Camera azimuth angle in degrees", GH_ParamAccess.item, 45.0);
            pManager.AddTextParameter("View Name", "viewName", "Name of the Rhino view to update", GH_ParamAccess.item, "Perspective");
            pManager.AddBooleanParameter("Apply", "apply", "Apply camera settings to view", GH_ParamAccess.item, false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Cam Location", "camLocation", "Camera location point", GH_ParamAccess.item);
            pManager.AddPointParameter("Cam Target", "camTarget", "Camera target point", GH_ParamAccess.item);
            pManager.AddTextParameter("Info", "info", "Info messages", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<Point3d> basePoints = new List<Point3d>();
            double ribHeight = 0.0;
            double margin = 0.0;
            double elevationDeg = 35.264;
            double azimuthDeg = 45.0;
            string viewName = "Perspective";
            bool apply = false;

            if (!DA.GetDataList(0, basePoints)) { /* allow empty */ }
            DA.GetData(1, ref ribHeight);
            DA.GetData(2, ref margin);
            DA.GetData(3, ref elevationDeg);
            DA.GetData(4, ref azimuthDeg);
            DA.GetData(5, ref viewName);
            DA.GetData(6, ref apply);

            List<string> infoList = new List<string>();

            if (double.IsNaN(elevationDeg)) elevationDeg = 35.264;
            if (double.IsNaN(azimuthDeg)) azimuthDeg = 45.0;
            if (string.IsNullOrEmpty(viewName)) viewName = "Perspective";
            if (double.IsNaN(ribHeight) || ribHeight < 0.0) ribHeight = 0.0;
            if (double.IsNaN(margin) || margin < 0.0) margin = 0.0;

            // Build bbox of basePoints, inflate by margin and ribHeight in +Z
            BoundingBox bbox = BoundingBox.Empty;
            if (basePoints != null && basePoints.Count > 0)
            {
                bbox = new BoundingBox(basePoints[0], basePoints[0]);
                for (int i = 1; i < basePoints.Count; i++) bbox.Union(basePoints[i]);
            }
            // Inflate
            Point3d bbMin = bbox.IsValid ? bbox.Min : Point3d.Origin;
            Point3d bbMax = bbox.IsValid ? bbox.Max : Point3d.Origin;
            bbMin = new Point3d(bbMin.X - margin, bbMin.Y - margin, bbMin.Z - margin);
            bbMax = new Point3d(bbMax.X + margin, bbMax.Y + margin, bbMax.Z + ribHeight + margin);
            BoundingBox infl = new BoundingBox(bbMin, bbMax);

            Point3d target = infl.IsValid ? infl.Center : Point3d.Origin;

            // Distance: pick a value bigger than the diagonal so we are sure to fit;
            // then ZoomBoundingBox will pull camera in to fit exactly.
            double diag = infl.IsValid ? infl.Diagonal.Length : 5000.0;
            double distance = Math.Max(diag * 1.5, 2000.0);

            double elRad = elevationDeg * Math.PI / 180.0;
            double azRad = azimuthDeg * Math.PI / 180.0;
            double horiz = distance * Math.Cos(elRad);
            Vector3d off = new Vector3d(
              horiz * Math.Cos(azRad),
              horiz * Math.Sin(azRad),
              distance * Math.Sin(elRad));
            Point3d camLoc = target + off;

            if (apply)
            {
                RhinoDoc rdoc = RhinoDoc.ActiveDoc;
                if (rdoc != null)
                {
                    RhinoView view = null;
                    foreach (RhinoView v in rdoc.Views)
                    {
                        if (string.Equals(v.ActiveViewport.Name, viewName, StringComparison.OrdinalIgnoreCase))
                        { view = v; break; }
                    }
                    if (view == null) view = rdoc.Views.ActiveView;
                    if (view != null)
                    {
                        // Set iso angle first
                        view.ActiveViewport.SetCameraLocations(target, camLoc);
                        view.ActiveViewport.CameraUp = Vector3d.ZAxis;
                        // Then zoom to fit bounding box - keeps direction, adjusts distance
                        if (infl.IsValid && infl.Diagonal.Length > 1e-6)
                        {
                            view.ActiveViewport.ZoomBoundingBox(infl);
                        }
                        view.Redraw();
                        infoList.Add("iso+zoom -> " + view.ActiveViewport.Name);
                    }
                    else
                    {
                        infoList.Add("no view found");
                    }
                }
            }
            infoList.Add("bbox diag = " + diag.ToString("F0"));
            infoList.Add("target = (" + target.X.ToString("F0") + ", " + target.Y.ToString("F0") + ", " + target.Z.ToString("F0") + ")");

            DA.SetData(0, camLoc);
            DA.SetData(1, target);
            DA.SetDataList(2, infoList);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_IsoCam");

        public override Guid ComponentGuid => new Guid("aa000008-8888-4888-8888-800000000008");
    }
}
