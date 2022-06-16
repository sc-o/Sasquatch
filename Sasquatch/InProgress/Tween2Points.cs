using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class Tween2Points : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the Tween2Points class.
        /// </summary>
        public Tween2Points()
          : base("Tween 2 Points", "TweenPt",
              "Creates a tween of two points based on a given ratio.",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Point 1", "P1", "The first point.", GH_ParamAccess.item);
            pManager.AddPointParameter("Point 2", "P2", "The second point.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Ratio", "R", "The ratio between the points to create the tween point through.", GH_ParamAccess.item, 0.5);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Tween Point", "T", "Tween point result.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Point3d p1 = Point3d.Unset;
            if (!DA.GetData(0, ref p1)) return;

            Point3d p2 = Point3d.Unset;
            if (!DA.GetData(1, ref p2)) return;

            double ratio = 0.5;
            if (!DA.GetData(2, ref ratio)) return;

            Point3d tween = UtilityFunctions.Tween2Points(p1, p2, ratio);

            DA.SetData(0, tween);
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
                return Properties.Resource.Tween_2_Points;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("78819112-e8cb-464a-a7ed-bf836314b7ac"); }
        }
    }
}