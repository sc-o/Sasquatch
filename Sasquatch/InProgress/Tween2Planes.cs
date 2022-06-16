using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class Tween2Planes : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the Tween2Planes class.
        /// </summary>
        public Tween2Planes()
          : base("Tween 2 Planes", "TweenPl",
              "Creates a tween of two planes based on a given ratio.",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Plane 1", "P1", "The first plane.", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane 2", "P2", "The second plane.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Ratio", "R", "The ratio between the planes to create the tween plane through.", GH_ParamAccess.item, 0.5);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPlaneParameter("Tween Plane", "T", "Tween plane result.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Plane p1 = Plane.Unset;
            if (!DA.GetData(0, ref p1)) return;

            Plane p2 = Plane.Unset;
            if (!DA.GetData(1, ref p2)) return;

            double ratio = 0.5;
            if (!DA.GetData(2, ref ratio)) return;

            Plane tween = UtilityFunctions.Tween2Planes(p1, p2, ratio);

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
                return Properties.Resource.Tween_2_Planes;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("cb286b98-09d9-49e9-b49d-aa75c4007ae9"); }
        }
    }
}