using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class Make2D : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the Make2D class.
        /// </summary>
        public Make2D()
          : base("Make 2D Expanded", "Make2DEx",
              "Make 2D with expanded output options.",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGeometryParameter("Geometry", "G", "Geometry to include (Breps, Meshes, and Curves only).", GH_ParamAccess.list);
            pManager.AddPlaneParameter("Clipping Planes", "C", "Optional clipping planes.", GH_ParamAccess.list);
            pManager.AddTextParameter("View", "V", "Name of view to use.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Tangent Edges", "Te", "Whether or not to compute tangent edges.", GH_ParamAccess.item, false);
            pManager.AddBooleanParameter("Tangent Seams", "Ts", "Whether or not to compute tangent seams.", GH_ParamAccess.item, false);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of operation. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddBooleanParameter("Run", "R", "Set to true to run.", GH_ParamAccess.item, false);
            pManager[1].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Visible Curves", "V", "List of visible curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Visible Index", "Vi", "The index of the source object for each visible curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Hidden Curves", "H", "List of hidden curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Hidden Index", "Hi", "The index of the source object for each hidden curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Silhouette Curves", "S", "List of sihouette curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Silhouette Index", "Vi", "The index of the source object for each silhouette curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Section Curves", "S", "List of section curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Section Index", "Vi", "The index of the source object for each section curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Duplicate Curves", "S", "List of duplicate curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Duplicate Index", "Vi", "The index of the source object for each duplicate curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Unset Curves", "S", "List of unset curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Unset Index", "Vi", "The index of the source object for each unset curve.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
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
            get { return new Guid("7a2f2ebc-5b99-446a-8419-96a589455363"); }
        }
    }
}