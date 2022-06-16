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
            pManager.AddCurveParameter("Silhouette Curves", "Sl", "List of sihouette curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Silhouette Index", "Sli", "The index of the source object for each silhouette curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Section Curves", "Sc", "List of section curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Section Index", "Sci", "The index of the source object for each section curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Duplicate Curves", "D", "List of duplicate curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Duplicate Index", "Di", "The index of the source object for each duplicate curve.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Unset Curves", "U", "List of unset curves", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Unset Index", "Ui", "The index of the source object for each unset curve.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var geo = new List<GeometryBase>();
            if (!DA.GetDataList(0, geo)) return;

            var clipping = new List<Plane>();
            DA.GetDataList(1, clipping);

            var view = "";
            if (!DA.GetData(2, ref view)) return;

            var tanEdges = false;
            if (!DA.GetData(3, ref tanEdges)) return;

            var tanSeams = false;
            if (!DA.GetData(4, ref tanSeams)) return;

            var tol = 0.001;
            if (!DA.GetData(5, ref tol)) return;

            var run = false;
            if (!DA.GetData(6, ref run)) return;

            Rhino.RhinoDoc rhinoDoc = Rhino.RhinoDoc.ActiveDoc;

            if (run) {
                var drawParam = new HiddenLineDrawingParameters
                {
                    AbsoluteTolerance = tol,
                    Flatten = true,
                    IncludeHiddenCurves = true,
                    IncludeTangentEdges = tanEdges,
                    IncludeTangentSeams = tanSeams
                };
                foreach (Plane c in clipping)
                {
                    drawParam.AddClippingPlane(c);
                }
                int index = -1;
                foreach (GeometryBase g in geo)
                {
                    index++;
                    drawParam.AddGeometry(g, index);
                }

                var foundView = rhinoDoc.Views.Find(view, true);

                if (foundView != null)
                {
                    drawParam.SetViewport(foundView.ActiveViewport);

                    HiddenLineDrawing drawing = HiddenLineDrawing.Compute(drawParam, true);

                    var visCurves = new List<Curve>();
                    var visIndex = new List<int>();
                    var hidCurves = new List<Curve>();
                    var hidIndex = new List<int>();
                    var silCurves = new List<Curve>();
                    var silIndex = new List<int>();
                    var secCurves = new List<Curve>();
                    var secIndex = new List<int>();
                    var dupCurves = new List<Curve>();
                    var dupIndex = new List<int>();
                    var unsCurves = new List<Curve>();
                    var unsIndex = new List<int>();

                    foreach(HiddenLineDrawingSegment segment in drawing.Segments)
                    {
                        var curve = segment.CurveGeometry.DuplicateCurve();
                        var objIndex = (int)segment.ParentCurve.SourceObject.Tag;
                        if (segment.IsSceneSilhouette)
                        {
                            silCurves.Add(curve);
                            silIndex.Add(objIndex);
                        }

                        if(segment.SegmentVisibility == HiddenLineDrawingSegment.Visibility.Visible)
                        {
                            visCurves.Add(curve);
                            visIndex.Add(objIndex);
                        }
                        else if (segment.SegmentVisibility == HiddenLineDrawingSegment.Visibility.Hidden)
                        {
                            hidCurves.Add(curve);
                            hidIndex.Add(objIndex);
                        }
                        else if (segment.SegmentVisibility == HiddenLineDrawingSegment.Visibility.Clipped)
                        {
                            secCurves.Add(curve);
                            secIndex.Add(objIndex);
                        }
                        else if (segment.SegmentVisibility == HiddenLineDrawingSegment.Visibility.Duplicate)
                        {
                            dupCurves.Add(curve);
                            dupIndex.Add(objIndex);
                        }
                        else if (segment.SegmentVisibility == HiddenLineDrawingSegment.Visibility.Unset)
                        {
                            unsCurves.Add(curve);
                            unsIndex.Add(objIndex);
                        }

                        DA.SetDataList(0, visCurves);
                        DA.SetDataList(1, visIndex);
                        DA.SetDataList(2, hidCurves);
                        DA.SetDataList(3, hidIndex);
                        DA.SetDataList(4, silCurves);
                        DA.SetDataList(5, silIndex);
                        DA.SetDataList(6, secCurves);
                        DA.SetDataList(7, secIndex);
                        DA.SetDataList(8, dupCurves);
                        DA.SetDataList(9, dupIndex);
                        DA.SetDataList(10, unsCurves);
                        DA.SetDataList(11, unsIndex);
                    }
                }
                else
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "View not found.");
                }
            }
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
                return Properties.Resource.Make_2d_Extended;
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