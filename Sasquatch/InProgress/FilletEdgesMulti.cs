using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Rhino.Geometry;
using GH_IO.Serialization;

namespace Sasquatch
{
    public class FilletEdgesMulti : GH_TaskCapableComponent<FilletEdgesMulti.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the FilletEdgesMulti class.
        /// </summary>
        public FilletEdgesMulti()
          : base("Fillet Edges Multi", "FilEdgeMulti",
              "Multi-Threaded Edge Fillet",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Shape", "S", "Shape to fillet.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Edge Indeces", "I", "Indices of edges to fillet.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Start Radii", "S", "Radii of fillet at start of edge for each edge.", GH_ParamAccess.list);
            pManager.AddNumberParameter("End Radii", "E", "Radii of fillet at end of edge for each edge. If no value is input, the start radii will be used", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Blend Type", "B", "Blend type to use for filleting. 0 = Chamfer, 1 = Fillet, 2 = Blend.", GH_ParamAccess.item, 1);
            pManager.AddIntegerParameter("Rail Type", "R", "Rail type to used for filleting. 0 = Distance From Edge, 1 = Rolling Ball, 2 = Distance Between Rails.", GH_ParamAccess.item, 1);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolerance. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager[4].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Shape", "S", "Filleted Shape.", GH_ParamAccess.item);
        }

        public class SolveResults
        {
            public Brep Fillet { get; set; }
        }

        private static SolveResults ComputeFillet(Brep brep, List<int> edgeIndices, List<double> startRadii, List<double> endRadii, int blendType, int railType, double tolerance)
        {
            SolveResults results = new SolveResults();
            

            return results;
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            if (InPreSolve)
            {
                Brep brep = null;
                List<int> edges = new List<int>();
                List<double> starts = new List<double>();
                List<double> ends = new List<double>();
                int blend = 1;
                int rail = 1;
                double tol = 0.001;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref brep) && DA.GetDataList(1, edges) && DA.GetDataList(2, starts) && DA.GetData(4, ref blend) && DA.GetData(5, ref rail) && DA.GetData(6, ref tol))
                {
                    if (!DA.GetDataList(3, ends)) ends = new List<double>(starts);

                    task = Task.Run(() => ComputeFillet(brep, edges, starts, ends, blend, rail, tol), CancelToken);
                }

                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                Brep brep = null;
                if (!DA.GetData(0, ref brep)) return;

                List<int> edges = new List<int>();
                if (!DA.GetDataList(1, edges)) return;

                List<double> starts = new List<double>();
                if (!DA.GetDataList(2, starts)) return;

                List<double> ends = new List<double>();
                if(!DA.GetDataList(3, ends)) ends = new List<double>(starts);

                int blend = 1;
                if (!DA.GetData(4, ref blend)) return;

                int rail = 1;
                if (!DA.GetData(5, ref rail)) return;

                double tol = 0.001;
                if (!DA.GetData(6, ref tol)) return;

                result = ComputeFillet(brep, edges, starts, ends, blend, rail, tol);
            }

            if (result != null)
            {
                DA.SetData(0, result.Fillet);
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
                return null;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("288e7d8c-4b9b-4df0-9ff4-3e6edf978f7d"); }
        }
    }
}