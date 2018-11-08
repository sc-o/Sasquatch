using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ConvexHullFromPlanes2D : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ConvexHullFromPlanes2D class.
        /// </summary>
        public ConvexHullFromPlanes2D()
          : base("2D Convex Hull From Planes", "2DConvexHullPl",
              "2D convex hull bounded by planes",
              "Sasquatch", "Shape Edit")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Base Plane", "B", "Base plane of convex hull.", GH_ParamAccess.item, Plane.WorldXY);
            pManager.AddPlaneParameter("Edge Planes", "P", "Plane defining hull bounds. Must be intersecting the base plane.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Optional absolute tolerance control. Defaults to document tolerance. Typically leave this unchanged", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddNumberParameter("Angle Tolerance", "A", "Optional angle tolerance in radians. Defaults to 1/10 document tolerance. Typically leave this unchanged", GH_ParamAccess.item, DocumentAngleTolerance() * 0.1);
            pManager.AddBooleanParameter("Negative Direction", "D", "True to compute convex hull in negative direction to edge planes. False for positive", GH_ParamAccess.item, true);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Vertices", "V", "Vertices of hull.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Boundary Curve", "C", "Boundary curve of hull.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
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
                return Properties.Resource.ConvexHullPlanes2d;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("2aa6909b-10cb-438a-994b-28dc59b6337d"); }
        }
    }
}