using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ConnectCrvEnds : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ConnectCrvEnds class.
        /// </summary>
        public ConnectCrvEnds()
          : base("Connect Curve Ends", "ConnectEnds",
              "Connects the start points and end points of a pair of curves with a straight line, creating a closed curve.",
              "Sasquatch", "Curve")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve 1", "C1", "First curve in pair.", GH_ParamAccess.item);
            pManager.AddCurveParameter("Curve 2", "C2", "Second curve in pair.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Flip Ends", "F", "Flips the ends of one curve, so the start point connects to the other curve's end point.", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Closed Curve", "C", "Closed curve with ends connected by lines.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve c1 = null;
            if(!DA.GetData(0, ref c1)) return;

            Curve c2 = null;
            if(!DA.GetData(1, ref c2)) return;

            bool flip = false;
            if(!DA.GetData(2, ref flip)) return;

            if (flip)
            {
                c2.Reverse();
            }

            var l1 = new Line(c1.PointAtStart, c2.PointAtStart).ToNurbsCurve() as Curve;
            var l2 = new Line(c1.PointAtEnd, c2.PointAtEnd).ToNurbsCurve() as Curve;

            var curveList = new Curve[] {c1, l2, c2, l1};

            var joinedCurves = Curve.JoinCurves(curveList);

            DA.SetDataList(0, joinedCurves);
        }

        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon
        {
            get
            {
                //You can add image files to your project resources and access them like this:
                // return Resources.IconForThisComponent;
                return Properties.Resource.ConnectCurveEnds;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("23ebbc6c-427c-4a7e-82fe-d9ac0935f2f8"); }
        }
    }
}