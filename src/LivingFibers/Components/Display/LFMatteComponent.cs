using System;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Rhino.Display;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace LivingFibers.Components.Display
{
    public class LFMatteComponent : GH_Component
    {
        public LFMatteComponent()
            : base("Living Fibers Matte Material", "LF Matte",
                "Display material from two colors blended by mix, with transparency and shine for animated transitions.",
                "Living Fibers", "07 | Display")
        {
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddColourParameter("Colour", "C1", "First diffuse colour", GH_ParamAccess.item, Color.LightGray);
            pManager.AddColourParameter("Colour 2", "C2", "Second diffuse colour", GH_ParamAccess.item, Color.LightGray);
            pManager.AddNumberParameter("Color Mix", "M", "Blend factor between C1 and C2 (0..1)", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("Shine", "S", "Surface shine (0..1, default 0 = fully matte)", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("Transparency", "T", "Transparency (0..1, default 0 = opaque)", GH_ParamAccess.item, 0.0);

            pManager[0].Optional = true;
            pManager[1].Optional = true;
            pManager[2].Optional = true;
            pManager[3].Optional = true;
            pManager[4].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Material", "M", "Low-gloss DisplayMaterial", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            object colour = null;
            object colour2 = null;
            double colorMix = 0.0;
            double shine = 0.0;
            double transparency = 0.0;

            DA.GetData(0, ref colour);
            DA.GetData(1, ref colour2);
            DA.GetData(2, ref colorMix);
            DA.GetData(3, ref shine);
            DA.GetData(4, ref transparency);

            if (double.IsNaN(shine) || double.IsInfinity(shine)) shine = 0.0;
            if (shine < 0.0) shine = 0.0; if (shine > 1.0) shine = 1.0;
            if (double.IsNaN(transparency) || double.IsInfinity(transparency)) transparency = 0.0;
            if (transparency < 0.0) transparency = 0.0; if (transparency > 1.0) transparency = 1.0;

            // Unwrap both colours - GH_Colour wrapper or raw Color
            Color c1 = Color.LightGray;
            if (colour is GH_Colour ghc) c1 = ghc.Value;
            else if (colour is Color cRaw) c1 = cRaw;

            Color c2 = c1;
            if (colour2 is GH_Colour ghc2) c2 = ghc2.Value;
            else if (colour2 is Color cRaw2) c2 = cRaw2;

            if (double.IsNaN(colorMix)) colorMix = 0.0;
            if (colorMix < 0.0) colorMix = 0.0;
            if (colorMix > 1.0) colorMix = 1.0;

            // Linear interpolate per channel
            int R = (int)Math.Round(c1.R + (c2.R - c1.R) * colorMix);
            int G = (int)Math.Round(c1.G + (c2.G - c1.G) * colorMix);
            int B = (int)Math.Round(c1.B + (c2.B - c1.B) * colorMix);
            Color diffuse = Color.FromArgb(255, R, G, B);

            DisplayMaterial mat = new DisplayMaterial(diffuse);
            mat.Diffuse = diffuse;
            // No specular highlight by default -> matte
            int specGray = (int)Math.Round(255.0 * shine);
            mat.Specular = Color.FromArgb(specGray, specGray, specGray);
            mat.Shine = shine * 0.5;  // GH shine scale; keep low
            mat.Emission = Color.Black;
            mat.IsTwoSided = true;
            mat.Transparency = transparency;
            mat.BackDiffuse = diffuse;

            DA.SetData(0, new GH_Material(mat));
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Matte");

        public override Guid ComponentGuid => new Guid("aa000009-9999-4999-8999-900000000009");
    }
}
