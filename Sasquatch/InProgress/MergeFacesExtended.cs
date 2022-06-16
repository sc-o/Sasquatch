using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class MergeFacesExtended : GH_TaskCapableComponent<MergeFacesExtended.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the MergeFacesExtended class.
        /// </summary>
        public MergeFacesExtended()
          : base("Merge Faces Extended", "MergeEx",
              "Multi-threaded merge faces with tolerance control",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep to simplify", GH_ParamAccess.item);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolerance. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddAngleParameter("Angle Tolerance", "A", "Angle tolerance in radians. Default is document tolerance.", GH_ParamAccess.item, DocumentAngleTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Simplified brep.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Before", "N0", "Number of faces before simplification.", GH_ParamAccess.item);
            pManager.AddIntegerParameter("After", "N1", "Number of faces after simplification.", GH_ParamAccess.item);
        }

        public class SolveResults
        {
            public Brep Merged { get; set; }
            public int N0 { get; set; }
            public int N1 { get; set; }
        }

        private static SolveResults ComputeMerge(Brep brep, double tolerance, double angleTolerance)
        {
            SolveResults result = new SolveResults();

            int n0 = brep.Faces.Count;
            int n1 = n0;
            if (n0 > 1)
            {
                brep.MergeCoplanarFaces(tolerance, angleTolerance);
                n1 = brep.Faces.Count;
            }

            result.Merged = brep;
            result.N0 = n0;
            result.N1 = n1;

            return result;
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

                var tol = 0.001;

                var atol = 0.01;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref brep) && DA.GetData(1, ref tol) && DA.GetData(2, ref atol))
                {
                    task = Task.Run(() => ComputeMerge(brep, tol, atol), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                Brep brep = null;
                if (!DA.GetData(0, ref brep)) return;

                var tol = 0.001;
                if (!DA.GetData(1, ref tol)) return;

                var atol = 0.01;
                if (!DA.GetData(2, ref atol)) return;

                result = ComputeMerge(brep, tol, atol);
            }

            if (result != null)
            {
                DA.SetData(0, result.Merged);
                DA.SetData(1, result.N0);
                DA.SetData(2, result.N1);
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
                return Properties.Resource.Merge_Faces_Extended;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("097a2223-644c-430a-8db1-06d5df10b56a"); }
        }
    }
}