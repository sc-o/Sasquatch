using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class TakeScreenshot : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public TakeScreenshot()
          : base("View Capture", "ViewCap",
              "Capture viewport to file",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Path", "P", "Filepath of .jpg, .png, or .bmp bitmap to save image to.", GH_ParamAccess.item);
            pManager.AddTextParameter("Viewport", "V", "Viewport to take screenshot of.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Width", "W", "Width of output bitmap.", GH_ParamAccess.item, 1920);
            pManager.AddIntegerParameter("Height", "H", "Height of output bitmap.", GH_ParamAccess.item, 1080);
            pManager.AddBooleanParameter("Run", "R", "Set to true to take screenshot.", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Success", "S", "True on successful bitmap capture.", GH_ParamAccess.item);
        }

        private readonly Rhino.RhinoDoc RhinoDocument = Rhino.RhinoDoc.ActiveDoc;

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string path = "";
            if(!DA.GetData(0, ref path)) return;

            string viewport = null;
            if(!DA.GetData(1, ref viewport)) return;

            int width = 1920;
            if(!DA.GetData(2, ref width)) return;

            int height = 1080;
            if(!DA.GetData(3, ref height)) return;

            bool run = false;
            if(!DA.GetData(4, ref run)) return;

            bool success = false;
            Rhino.Display.RhinoView ssView = RhinoDocument.Views.Find(viewport, false);

            /**
            if (ssView == null)
            {
                Print("Viewport not found");
            }

            if (path == null)
            {
                Print("No path set");
            }

            if (width == 0 || height == 0)
            {
                Print("Dimensions not set. Defaulting to 1920x1080");
                width = 1920;
                height = 1080;
            }
            **/

            if (run == true && path != null && ssView != null)
            {
                System.Drawing.Bitmap screenshot = Rhino.Display.DisplayPipeline.DrawToBitmap(ssView.ActiveViewport, width, height);
                try
                {
                    if (screenshot != null)
                    {
                        screenshot.Save(path);
                        success = true;
                    }
                }
                catch (Exception)
                {
                    //Print("There was a problem saving the file. Make sure the path is valid");
                    success = false;
                }
            }

            DA.SetData(0, success);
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
                return Properties.Resource.TakeScreenshot;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("4f9c1656-a5a9-4ce6-97b1-09cfe6ae93ae"); }
        }
    }
}