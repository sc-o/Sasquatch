using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Grasshopper.Kernel.Data;
using Rhino.Geometry;
using System.Drawing;
using System.Reflection;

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

            IGH_Goo itemGoo = null;
            if(!DA.GetData(1, ref itemGoo)) return;

            var item = ConvertGoo(itemGoo);

            var indeces = new List<int>();

            if (goos.Count > 0) {
                for (int i = 0; i < goos.Count; i++)
                {
                    var obj = ConvertGoo(goos[i]);
                    if (obj.GetType() == item.GetType() && obj == item)
                    {
                        indeces.Add(i);
                    }
                }
            }

            DA.SetDataList(0, indeces);
        }

        public dynamic ConvertGoo(IGH_Goo goo)
        {
            dynamic item;

            //goo.CastTo<Object>(out var obj);
            
            if (goo.CastTo<bool>(out var bt2)) item = bt2;
            else if (goo.CastTo<int>(out var it2)) item = it2;
            else if (goo.CastTo<double>(out var dt2)) item = dt2;
            else if (goo.CastTo<Complex>(out var ct2)) item = ct2;
            else if (goo.CastTo<string>(out var st2)) item = st2;
            else if (goo.CastTo<DateTime>(out var dtt2)) item = dtt2;
            else if (goo.CastTo<Color>(out var cot2)) item = cot2;
            else if (goo.CastTo<Guid>(out var gt2)) item = gt2;
            else item = goo;

            return item;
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