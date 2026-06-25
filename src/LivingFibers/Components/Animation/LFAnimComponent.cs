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
    public class LFAnimComponent : GH_Component
    {
        public LFAnimComponent()
            : base("Living Fibers Animation Schedule", "LF Anim",
                "Master animation driver: routes T through 8 smoothstep-eased stages into every parameter, transparency and color mix.",
                "Living Fibers", "06 | Animation")
        {
        }

        private double Stage(double T, double a, double b)
        {
            double u = (T - a) / (b - a);
            if (u <= 0.0) return 0.0;
            if (u >= 1.0) return 1.0;
            return u * u * (3.0 - 2.0 * u);
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("T", "T", "Master time in [0..1]", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("baseLength_target", "bL", "Target base length", GH_ParamAccess.item, 0.0);
            pManager.AddIntegerParameter("divCount_target", "dC", "Target number of ribs (kept constant)", GH_ParamAccess.item, 0);
            pManager.AddIntegerParameter("stationCount_target", "sC", "Target station intervals per rib (S, gives S+1 station points)", GH_ParamAccess.item, 0);
            pManager.AddNumberParameter("LminRatio_target", "Lmn", "Target Lmin ratio", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("LmaxRatio_target", "Lmx", "Target Lmax ratio", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("bulgeAmp_target", "bA", "Target bulge amplitude", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("bendA_target", "bnA", "Target bend A", GH_ParamAccess.item, 0.0);
            pManager.AddNumberParameter("baseBend_target", "bB", "Target base bend (e.g. 0.95)", GH_ParamAccess.item, 0.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("baseLength_now", "bL", "Current base length", GH_ParamAccess.item);
            pManager.AddIntegerParameter("divCount_now", "dC", "Current rib count (stays full)", GH_ParamAccess.item);
            pManager.AddIntegerParameter("revealRibCount", "rR", "Number of ribs revealed (0..divCount)", GH_ParamAccess.item);
            pManager.AddIntegerParameter("stationCount_now", "sC", "Current station count (stays full)", GH_ParamAccess.item);
            pManager.AddIntegerParameter("revealStationCount", "rS", "Number of station points revealed (0..S+1)", GH_ParamAccess.item);
            pManager.AddNumberParameter("LminRatio_now", "Lmn", "Current Lmin ratio", GH_ParamAccess.item);
            pManager.AddNumberParameter("LmaxRatio_now", "Lmx", "Current Lmax ratio", GH_ParamAccess.item);
            pManager.AddBooleanParameter("rebuild_now", "rb", "Loft rebuild flag (only after helpers vanish)", GH_ParamAccess.item);
            pManager.AddNumberParameter("bulgeAmp_now", "bA", "Current bulge amplitude", GH_ParamAccess.item);
            pManager.AddNumberParameter("bendA_now", "bnA", "Current bend A", GH_ParamAccess.item);
            pManager.AddNumberParameter("baseBend_now", "bB", "Current base bend", GH_ParamAccess.item);
            pManager.AddNumberParameter("transparency_now", "tr", "Current surface transparency", GH_ParamAccess.item);
            pManager.AddNumberParameter("colorMix_now", "cM", "Current color mix (0=red, 1=sand/wool)", GH_ParamAccess.item);
            pManager.AddTextParameter("info", "i", "Stage info text", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            double T = 0.0;
            double baseLength_target = 0.0;
            int divCount_target = 0;
            int stationCount_target = 0;
            double LminRatio_target = 0.0;
            double LmaxRatio_target = 0.0;
            double bulgeAmp_target = 0.0;
            double bendA_target = 0.0;
            double baseBend_target = 0.0;

            if (!DA.GetData(0, ref T)) return;
            if (!DA.GetData(1, ref baseLength_target)) return;
            if (!DA.GetData(2, ref divCount_target)) return;
            if (!DA.GetData(3, ref stationCount_target)) return;
            if (!DA.GetData(4, ref LminRatio_target)) return;
            if (!DA.GetData(5, ref LmaxRatio_target)) return;
            if (!DA.GetData(6, ref bulgeAmp_target)) return;
            if (!DA.GetData(7, ref bendA_target)) return;
            if (!DA.GetData(8, ref baseBend_target)) return;

            if (double.IsNaN(T) || double.IsInfinity(T)) T = 0.0;
            if (T < 0.0) T = 0.0;
            if (T > 1.0) T = 1.0;

            double s1 = Stage(T, 0.000, 0.125);  // base length
            double s2 = Stage(T, 0.125, 0.250);  // rib reveal
            double s3 = Stage(T, 0.250, 0.375);  // station reveal
            double s4 = Stage(T, 0.375, 0.500);  // cross-curve growth (Lmin/Lmax ratios)
            // 0.500..0.625 is the PAUSE
            double s6 = Stage(T, 0.625, 0.750);  // bulge amp
            double s7 = Stage(T, 0.750, 0.875);  // bendA
            double s8 = Stage(T, 0.875, 1.000);  // baseBend

            double baseLength_now = baseLength_target * s1;
            int divCount_now = divCount_target;                              // stays full
            int revealRibCount = (int)Math.Round(divCount_target * s2);       // 0..divCount
            int stationCount_now = stationCount_target;                       // stays full
            int totalSPts = stationCount_target + 1;
            int revealStationCount = (int)Math.Round(totalSPts * s3);          // 0..S+1
            double LminRatio_now = LminRatio_target * s4;
            double LmaxRatio_now = LmaxRatio_target * s4;
            bool rebuild_now = (T >= 0.500);                                   // loft only after helpers vanish
            double bulgeAmp_now = bulgeAmp_target * s6;
            double bendA_now = bendA_target * s7;
            double baseBend_now = baseBend_target * s8;

            // Surface transparency: 0.7 (very transparent) at T=0.5 -> 0.0 (solid) at T=0.5625
            // Lines remain visible during this window so the user sees both the line-build
            // and the new red translucent surface, then the surface becomes solid.
            double tStart = 0.500;
            double tEnd = 0.5625;
            double trans;
            if (T <= tStart) trans = 0.8;
            else if (T >= tEnd) trans = 0.0;
            else
            {
                double u = (T - tStart) / (tEnd - tStart);
                u = u * u * (3.0 - 2.0 * u);  // smoothstep
                trans = 0.8 * (1.0 - u);
            }
            double transparency_now = trans;

            // Color mix: 0 = red (transparent intro), 1 = sand/wool (final look).
            // Smoothstep across the second half of stage 5 so red fades into sand once
            // the surface has reached full opacity.
            double cStart = 0.5625;
            double cEnd = 0.625;
            double cMix;
            if (T <= cStart) cMix = 0.0;
            else if (T >= cEnd) cMix = 1.0;
            else
            {
                double u = (T - cStart) / (cEnd - cStart);
                cMix = u * u * (3.0 - 2.0 * u);
            }
            double colorMix_now = cMix;

            string stageName;
            if (T < 0.125) stageName = "1) Base grows";
            else if (T < 0.250) stageName = "2) Ribs distribute";
            else if (T < 0.375) stageName = "3) Stations distribute";
            else if (T < 0.500) stageName = "4) Cross-curves grow";
            else if (T < 0.625) stageName = "5) Loft settles";
            else if (T < 0.750) stageName = "6) Bulge appears";
            else if (T < 0.875) stageName = "7) Bend A applies";
            else stageName = "8) Base rounds to dome";

            string info = "T=" + T.ToString("0.000") + "  " + stageName;

            DA.SetData(0, baseLength_now);
            DA.SetData(1, divCount_now);
            DA.SetData(2, revealRibCount);
            DA.SetData(3, stationCount_now);
            DA.SetData(4, revealStationCount);
            DA.SetData(5, LminRatio_now);
            DA.SetData(6, LmaxRatio_now);
            DA.SetData(7, rebuild_now);
            DA.SetData(8, bulgeAmp_now);
            DA.SetData(9, bendA_now);
            DA.SetData(10, baseBend_now);
            DA.SetData(11, transparency_now);
            DA.SetData(12, colorMix_now);
            DA.SetData(13, info);
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LF_Anim");

        public override Guid ComponentGuid => new Guid("aa000007-7777-4777-8777-700000000007");
    }
}
