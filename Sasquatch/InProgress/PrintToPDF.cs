using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class PrintToPDF : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the PrintToPDF class.
        /// </summary>
        public PrintToPDF()
          : base("Print To PDF", "PrintPDF",
              "Prints a viewport to PDF",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("V", "Viewport", "Viewport to print", GH_ParamAccess.item);
            pManager.AddIntegerParameter("W", "Width", "Width of page in pixels", GH_ParamAccess.item, 1920);
            pManager.AddIntegerParameter("H", "Height", "Height of page in pixels", GH_ParamAccess.item, 1080);
            pManager.AddIntegerParameter("D", "DPI", "Dots-per-inch of page", GH_ParamAccess.item, 120);
            pManager.AddTextParameter("P", "Path", "File path of pdf", GH_ParamAccess.item);
            pManager.AddBooleanParameter("R", "Run", "Set to true to print pdf", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("R", "Ran", "True if printing was attempted", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var viewName = "";
            if (!DA.GetData(0, ref viewName)) return;

            var width = 1920;
            if (!DA.GetData(1, ref width)) return;

            var height = 1080;
            if (!DA.GetData(2, ref height)) return;

            var dpi = 120;
            if (!DA.GetData(3, ref dpi)) return;

            var path = "";
            if (!DA.GetData(4, ref path)) return;

            var run = false;
            if (!DA.GetData(5, ref run)) return;

            Rhino.RhinoDoc rhinoDoc = Rhino.RhinoDoc.ActiveDoc;

            var view = rhinoDoc.Views.Find(viewName, true);
            var settings = new Rhino.Display.ViewCaptureSettings(view, new System.Drawing.Size(width, height), 150);
            settings.DrawAxis = false;
            settings.DrawBackground = true;
            settings.DrawClippingPlanes = false;
            settings.DrawGrid = false;
            settings.DrawLights = false;
            settings.DrawLockedObjects = true;
            settings.DrawMargins = false;
            settings.DrawSelectedObjectsOnly = false;
            settings.DrawWallpaper = false;

            if (run)
            {
                var pdf = Rhino.FileIO.FilePdf.Create();
                int pageNum = pdf.AddPage(settings);
                System.Drawing.Bitmap screenshot = Rhino.Display.DisplayPipeline.DrawToBitmap(view.ActiveViewport, width, height);
                //var screenshot = new System.Drawing.Bitmap(1, 1);
                pdf.DrawBitmap(pageNum, screenshot, 0, 0, width, height, 0);
                pdf.Write(path);
            }

            DA.SetData(0, run);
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
                return null;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("54e9a1b6-26a1-4a6a-bb90-911a4ac997dc"); }
        }
    }
}