using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class RemoveFirstItem : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the RemoveFirstItem class.
        /// </summary>
        public RemoveFirstItem()
          : base("Remove First Item", "ReFirst",
              "Removes the first items from a list",
              "Sasquatch", "Utilities")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("List", "L", "List to remove items from.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Number of Items", "I", "Number of items to remove. Default is 1", GH_ParamAccess.item, 1);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("List", "L", "List with items removed.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var list = new List<Object>();
            if(!DA.GetDataList(0, list)) return;

            int items = 1;
            if(!DA.GetData(1, ref items)) return;

            if (list.Count != 0 && list != null) {
                if (list.Count < items)
                {
                    items = list.Count;
                }
                list.RemoveRange(0, items);
            }

            DA.SetDataList(0, list);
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
                return Properties.Resource.RemoveFirstItem;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("84566cf9-e04a-45ff-ba4c-3403d91b45a4"); }
        }
    }
}