using System;
using System.Web;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;

namespace Sasquatch
{
    public class PrintToPDF : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the PrintToPDF class.
        /// </summary>
        public PrintToPDF()
          : base("Print To PDF", "PrintPDF",
              "Prints a viewport to PDF. Work In Progress.",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Vector Viewport", "V", "Viewport for vector print. If empty, vectors will not be drawn. The vectors will be drawn on top of the bitmap layer.", GH_ParamAccess.item);
            pManager.AddTextParameter("Bitmap Viewport", "B", "Viewport for bitmap print. If empty, bitmaps will not be drawn. The bitmap will be drawn under the vector layer using the active view style.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Width", "W", "Width of page in pixels", GH_ParamAccess.item, 1920);
            pManager.AddIntegerParameter("Height", "H", "Height of page in pixels", GH_ParamAccess.item, 1080);
            pManager.AddIntegerParameter("DPI", "D", "Dots-per-inch of page", GH_ParamAccess.item, 120);
            pManager.AddTextParameter("Path", "P", "File path of pdf", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Run", "R", "Set to true to print pdf", GH_ParamAccess.item, false);

            pManager[0].Optional = true;
            pManager[1].Optional = true;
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
            bool vecOn = DA.GetData(0, ref viewName);
            if (viewName == null || viewName == "") vecOn = false;

            var bitViewName = "";
            bool bitOn = DA.GetData(1, ref bitViewName);
            if (bitViewName == null || bitViewName == "") bitOn = false;

            if (!vecOn && !bitOn) return;

            var width = 5120;
            if (!DA.GetData(2, ref width)) return;

            var height = 2880;
            if (!DA.GetData(3, ref height)) return;

            var dpi = 320;
            if (!DA.GetData(4, ref dpi)) return;

            var path = "";
            if (!DA.GetData(5, ref path)) return;

            var run = false;
            if (!DA.GetData(6, ref run)) return;

            Rhino.RhinoDoc rhinoDoc = Rhino.RhinoDoc.ActiveDoc;

            Rhino.Display.RhinoView vecView = null;
            Rhino.Display.RhinoView bitView = null;
            Rhino.Display.ViewCaptureSettings settings = null;

            if (vecOn)
            {
                vecView = rhinoDoc.Views.Find(viewName, true);
                if (vecView != null)
                {
                    settings = new Rhino.Display.ViewCaptureSettings(vecView, new System.Drawing.Size(width, height), dpi)
                    {
                        DrawAxis = false,
                        DrawBackground = true,
                        DrawClippingPlanes = false,
                        DrawGrid = false,
                        DrawLights = false,
                        DrawLockedObjects = true,
                        DrawMargins = false,
                        DrawSelectedObjectsOnly = false,
                        DrawWallpaper = false
                    };
                }
            }

            if(bitOn)
            {
                bitView = rhinoDoc.Views.Find(bitViewName, true);
            }

            if (run)
            {
                var pdf = Rhino.FileIO.FilePdf.Create();
                int pageNum;
                if (vecView != null) pageNum = pdf.AddPage(settings);
                else pageNum = pdf.AddPage(width, height, dpi);

                string refPath = "";
                if (bitView != null) refPath = System.IO.Path.GetTempPath() + "tempGHpdfOutput.pdf";
                else refPath = path;

                pdf.Write(refPath);

                if (bitView != null)
                {
                    // open the reader
                    PdfReader reader = new PdfReader(refPath);
                    Rectangle size = reader.GetPageSizeWithRotation(1);
                    Document document = new Document(size);

                    // open the writer
                    FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write); //need to load pdf into memory to be able to re-write to original path. to-do.
                    PdfWriter writer = PdfWriter.GetInstance(document, fs);
                    document.Open();

                    // the pdf content
                    PdfContentByte cb = writer.DirectContent;

                    double viewAspect = (double)bitView.Size.Height / (double)bitView.Size.Width;
                    int screenshotHeight = (int)(viewAspect * width);
                    //var screenshot = (System.Drawing.Image)Rhino.Display.DisplayPipeline.DrawToBitmap(view.ActiveViewport, width, height);
                    var screenshot = (System.Drawing.Image)bitView.CaptureToBitmap(new System.Drawing.Size(width, screenshotHeight), false, false, false);
                    Image bg = Image.GetInstance(screenshot, System.Drawing.Imaging.ImageFormat.Png);
                    bg.SetDpi(dpi, dpi);
                    //bg.ScaleToFitHeight = false;

                    bg.ScaleToFit(size);
                    bg.SetAbsolutePosition(0, ((height - screenshotHeight) / 2) * size.Height / (float)height);
                    bg.Alignment = Image.UNDERLYING;

                    cb.AddImage(bg);

                    // create the new page and add it to the pdf
                    PdfImportedPage page = writer.GetImportedPage(reader, 1);
                    cb.AddTemplate(page, 0, 0);

                    // close the streams and voilá the file should be changed :)
                    document.Close();
                    fs.Close();
                    writer.Close();
                    reader.Close();
                    
                }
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
                return Properties.Resource.PrintToPDF;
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