using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class Tween2Vectors : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the Tween2Vectors class.
        /// </summary>
        public Tween2Vectors()
          : base("Tween 2 Vectors", "TweenVec",
              "Creates a tween of two vectors based on a given ratio.",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddVectorParameter("Vector 1", "V1", "The first vector.", GH_ParamAccess.item);
            pManager.AddVectorParameter("Vector 2", "V2", "The second vector.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Ratio", "R", "The ratio between the vectors to create the tween vector through.", GH_ParamAccess.item, 0.5);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddVectorParameter("Tween Vector", "T", "Tween vector result.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Vector3d v1 = Vector3d.Unset;
            if (!DA.GetData(0, ref v1)) return;

            Vector3d v2 = Vector3d.Unset;
            if (!DA.GetData(1, ref v2)) return;

            double ratio = 0.5;
            if (!DA.GetData(2, ref ratio)) return;

            Vector3d tween = UtilityFunctions.Tween2Vectors(v1, v2, ratio);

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
                return Properties.Resource.Tween_2_Vectors;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("a8bcc0fe-c88b-4525-833f-9e16db562a46"); }
        }
    }
}