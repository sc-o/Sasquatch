using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ShrinkTrimmedFaces : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ShrinkTrimmedSurfaces class.
        /// </summary>
        public ShrinkTrimmedFaces()
          : base("Shrink Trimmed Faces", "ShrinkFaces",
              "Shrinks underlying surfaces of each face of a brep or surface as much as possible to match the size of the face's trim.",
              "Sasquatch", "Brep")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep or surface with faces to shrink.", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep with shrunk faces.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Brep b = null;
            if (!DA.GetData(0, ref b)) return;

            foreach(var bFace in b.Faces)
            {
                bFace.ShrinkFace(0);
            }

            DA.SetData(0, b);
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
                return Properties.Resource.ShrinkTrimmedFaces;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("f5827c2d-432e-4355-bc27-fbe45a042c78"); }
        }
    }
}