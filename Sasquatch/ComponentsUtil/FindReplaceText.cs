using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FindReplaceText : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the FindReplaceText class.
        /// </summary>
        public FindReplaceText()
          : base("Replace Text List", "FindReplace",
              "A list compatible componet for finding and replacing text",
              "Sasquatch", "Utilities")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Text", "T", "Text to operate on.", GH_ParamAccess.item);
            pManager.AddTextParameter("Find", "F", "Text to find", GH_ParamAccess.list);
            pManager.AddTextParameter("Replace", "R", "Text to replace", GH_ParamAccess.list);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Resulting Text", "T", "Text with matcing strings replaced", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string text = "";
            if(!DA.GetData(0, ref text)) return;

            List<string> find = new List<string>();
            if(!DA.GetDataList(1, find)) return;

            List<string> replace = new List<string>();
            if(!DA.GetDataList(2, replace)) return;

            int count = Math.Min(find.Count, replace.Count);
            string newText = text;
            for (int i = 0; i < count; i++)
            {
                newText = text.Replace(find[i], replace[i]);
                //if (newText != text) break;
                text = newText;
            }

            DA.SetData(0, newText);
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
                return Properties.Resource.FindReplaceText;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("aacc6740-f20d-48a8-a54a-a092c300f66a"); }
        }
    }
}