using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Grasshopper.Kernel.Data;
using Rhino.Geometry;
using System.Drawing;

namespace Sasquatch
{
    public class FindAllItems : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the FindAllItems class.
        /// </summary>
        public FindAllItems()
          : base("Find All Items", "FindAll",
              "Returns the index of all items matching an item being searched for in a list.",
              "Sasquatch", "Utilities")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("List", "L", "List to search.", GH_ParamAccess.list);
            pManager.AddGenericParameter("Item", "I", "Item to search for.", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Item Indeces", "I", "All indeces of items in list", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var goos = new List<IGH_Goo>();
            if(!DA.GetDataList(0, goos)) return;

            IGH_Goo item = null;
            if(!DA.GetData(1, ref item)) return;

            var objs = new List<Object>();

            foreach(IGH_Goo goo in goos)
            {
                if (goo.CastTo<bool>(out var bt)) objs.Add(bt);
                else if (goo.CastTo<int>(out var it)) objs.Add(it);
                else if (goo.CastTo<double>(out var dt)) objs.Add(dt);
                else if (goo.CastTo<Complex>(out var ct)) objs.Add(ct);
                else if (goo.CastTo<string>(out var st)) objs.Add(st);
                else if (goo.CastTo<DateTime>(out var dtt)) objs.Add(dtt);
                else if (goo.CastTo<Color>(out var cot)) objs.Add(cot);
                else if (goo.CastTo<Guid>(out var gt)) objs.Add(gt);
            }

            var indeces = new List<int>();

            if (objs.Count > 0) {
                for (int i = 0; i < objs.Count; i++)
                {
                    if (objs[i] == item)
                    {
                        indeces.Add(i);
                    }
                }
            }

            DA.SetDataList(0, indeces);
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
                return Properties.Resource.FindAllItems;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("612f03b9-9594-4046-922b-b845ca7975a9"); }
        }
    }
}