using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class TextRegexSplit : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the TextRegexSplit class.
        /// </summary>
        public TextRegexSplit()
          : base("Text Regex Split", "RegexSplit",
              "Split text with a text pattern.",
              "Sasquatch", "Utilities")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Text", "T", "Text to split.", GH_ParamAccess.item);
            pManager.AddTextParameter("Pattern", "P", "Pattern to use for text splitting.", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Text Result", "T", "Split text result", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string text = "";
            if(!DA.GetData(0, ref text)) return;

            string pattern = "";
            if(!DA.GetData(1, ref pattern)) return;

            DA.SetDataList(0, System.Text.RegularExpressions.Regex.Split(text, pattern));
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
                return Properties.Resource.TextRegexSplit;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("aa828814-7ee4-4e9a-b08a-e4b27212432f"); }
        }
    }
}