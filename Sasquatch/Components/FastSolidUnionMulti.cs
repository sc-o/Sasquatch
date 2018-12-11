using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FastSolidUnionMulti : GH_TaskCapableComponent<FastSolidUnionMulti.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the FastSolidUnion class.
        /// </summary>
        public FastSolidUnionMulti()
          : base("Fast Solid Union", "FastSUnion",
              "Multi-Threaded Boolean Union. Not yet as optimized as the fast solid difference component.",
              "Sasquatch", "Shape Edit")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Breps", "B", "Breps to union as list", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of union. Defaults to document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Solid union result", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public Brep[] Union { get; set; }
        }

        private static SolveResults ComputeUnion(List<Brep> breps, double tolerance)
        {
            SolveResults results = new SolveResults();

            Brep[] unionResults = Brep.CreateBooleanUnion(breps, tolerance);
            if (unionResults != null && unionResults.Length != 0)
            {
                results.Union = unionResults;
            }

            else results.Union = breps.ToArray();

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
                List<Brep> breps = new List<Brep>();
                //if(!DA.GetDataList(0, breps)) return;

                double tol = 0.001;
                //DA.GetData(1, ref tol);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, breps) && DA.GetData(1, ref tol))
                {
                    task = Task.Run(() => ComputeUnion(breps, tol), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                List<Brep> breps = new List<Brep>();
                if (!DA.GetDataList(0, breps)) return;

                double tol = 0.001;
                if(!DA.GetData(1, ref tol)) return;

                result = ComputeUnion(breps, tol);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Union);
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
                return Properties.Resource.FastSolidUnion;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("1b05f28a-6b14-488a-ab1d-6dfe292ed51b"); }
        }
    }
}