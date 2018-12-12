using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class Null : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the Null class.
        /// </summary>
        public Null()
          : base("Null", "Null",
              "Generates a null item or list of null items",
              "Sasquatch", "Utilities")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddIntegerParameter("Count", "C", "Number of nulls to output. Default is 1", GH_ParamAccess.item, 1);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Nulls", "N", "Nulls as list", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            int count = 1;
            if(!DA.GetData(0, ref count)) return;

            List<Object> nulls = new List<Object>();

            for(int i = 0; i < count; i++)
            {
                nulls.Add(null);
            }

            DA.SetDataList(0, nulls);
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
                return Properties.Resource.NullItem;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("ae82c0a3-702e-4fc4-aaa2-497b4ecb6eae"); }
        }
    }
}