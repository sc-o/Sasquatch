using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FastSolidIntersectMulti : GH_TaskCapableComponent<FastSolidIntersectMulti.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the FastSolidIntersectMulti class.
        /// </summary>
        public FastSolidIntersectMulti()
          : base("Fast Solid Intersect", "FastSInt",
              "Multi-Threaded Boolean Intersection. Not yet as optimized as the fast solid difference component.",
              "Sasquatch", "Shape Edit")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("First Brep Set", "A", "First set of breps as list.", GH_ParamAccess.list);
            pManager.AddBrepParameter("Second Brep Set", "B", "Second set of breps as list", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of solid intersecion. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Solid intersection result", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public Brep[] Intersection { get; set; }
        }

        private static SolveResults ComputeIntersection(List<Brep> setA, List<Brep> setB, double tolerance)
        {
            SolveResults results = new SolveResults();

            Brep[] intersectionResults = Brep.CreateBooleanIntersection(setA, setB, tolerance);
            
            results.Intersection = intersectionResults;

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
                List<Brep> setA = new List<Brep>();
                //if(!DA.GetDataList(0, setA)) return;

                List<Brep> setB = new List<Brep>();
                //if(!DA.GetDataList(1, setB)) return;

                double tol = 0.001;
                //DA.GetData(2, ref tol);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, setA) && DA.GetDataList(1, setB) && DA.GetData(2, ref tol))
                {
                    task = Task.Run(() => ComputeIntersection(setA, setB, tol), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                List<Brep> setA = new List<Brep>();
                if (!DA.GetDataList(0, setA)) return;

                List<Brep> setB = new List<Brep>();
                if (!DA.GetDataList(1, setB)) return;

                double tol = 0.001;
                if(!DA.GetData(2, ref tol)) return;

                result = ComputeIntersection(setA, setB, tol);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Intersection);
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
                return Properties.Resource.FastSolidIntersect;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("91a98ae6-97c9-4755-a62f-eddd823fa3b2"); }
        }
    }
}