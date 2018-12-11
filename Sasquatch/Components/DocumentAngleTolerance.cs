using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class DocumentAngleTolerance : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the DocumentAngleTolerance class.
        /// </summary>
        public DocumentAngleTolerance()
          : base("Document Angle Tolerance", "DocAngleTol",
              "Retrieves the active Rhino document's angle tolerance in radians.",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("Factor", "F", "Factor to multiply tolerance by", GH_ParamAccess.item, 1.0);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Angle Tolerance", "T", "The Rhino document's absolute tolerance in radians.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            double factor = 1.0;
            if(!DA.GetData(0, ref factor)) return;

            DA.SetData(0, DocumentAngleTolerance() * factor);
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
                return Properties.Resource.DocumentAngleTolerance;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("75a2844a-4175-491f-9786-50e78f4e72b5"); }
        }
    }
}