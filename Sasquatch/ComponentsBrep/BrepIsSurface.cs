using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class BrepIsSurface : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the IsSurface class.
        /// </summary>
        public BrepIsSurface()
          : base("Brep is Surface", "IsSrf",
              "Checks to see if a brep is a surface and if it is trimmed",
              "Sasquatch", "Brep")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep to check", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Is Surface", "S", "True if the brep is a surface", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Is Untrimmed Surface", "T", "True if the brep is an untrimmed surface", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Brep brep = null;
            if(!DA.GetData(0, ref brep)) return;

            DA.SetData(0, brep.Faces.Count == 1);

            DA.SetData(1, brep.IsSurface);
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
                return Properties.Resource.BrepIsSurface;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("0fa6e520-6b9d-4c02-8bec-fffeed6bc093"); }
        }
    }
}