using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace LivingFibers
{
    public class LivingFibersInfo : GH_AssemblyInfo
    {
        public override string Name        => "Living Fibers";
        public override string Version     => "0.1.0";
        public override string Description =>
            "Living Fibers - parametric wave-fin geometry for robotic dry needle-felting of Catalan wool. " +
            "Generates interlocking ribbon surfaces from a single plan curve, morphing through 8 animation stages " +
            "from straight wall to closed dome cocoon. IAAC MAA Term 3.";
        public override string AuthorName  => "Leonard Elias Boker / Living Fibers (IAAC Group 1)";
        public override string AuthorContact => "leonard.elias.boker@students.iaac.net";
        public override Guid Id            => new Guid("a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d");
        public override Bitmap Icon        => IconHelper.Load("LF_Base");
    }
}
