using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SplitBrepWithCurve : GH_TaskCapableComponent<SplitBrepWithCurve.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the SplitBrepWithCurve class.
        /// </summary>
        public SplitBrepWithCurve()
          : base("Split Brep with Curves", "SplitBrep",
              "Split a brep wth a collection of curves",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep to split", GH_ParamAccess.item);
            pManager.AddCurveParameter("Curves", "C", "Splitting curves as list", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for intersection. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Split Breps", "B", "Result of split.", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public Brep[] Split { get; set; }
        }

        private static SolveResults ComputeSplit(Brep brep, List<Curve> curves, double tolerance)
        {
            SolveResults results = new SolveResults();
            if (brep == null)
            {
                results.Split = new Brep[] { brep };
            }

            else
            {
                var split = brep.Split(curves, tolerance);
                if (split.Length == 0)
                {
                    results.Split = new Brep[] { brep };
                }
                else
                {
                    results.Split = split;
                }
            }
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

                var curves = new List<Curve>();

                var tol = 0.001;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref brep) && DA.GetDataList(1, curves) && DA.GetData(2, ref tol))
                {
                    task = Task.Run(() => ComputeSplit(brep, curves, tol), CancelToken);
                }

                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                Brep brep = null;
                if (!DA.GetData(0, ref brep)) return;

                var curves = new List<Curve>();
                if (!DA.GetDataList(1, curves)) return;

                var tol = 0.001;
                if (!DA.GetData(2, ref tol)) return;

                result = ComputeSplit(brep, curves, tol);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Split);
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
                return Properties.Resource.Split_Brep_With_Curves;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("717eea98-04e7-4b12-b35e-4896829964b2"); }
        }
    }
}