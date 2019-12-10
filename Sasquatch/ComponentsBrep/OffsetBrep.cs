using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class OffsetBrep : GH_TaskCapableComponent<OffsetBrep.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the OffsetBrep class.
        /// </summary>
        public OffsetBrep()
          : base("Offset Brep", "OffsetBrep",
              "Offsets a brep into an open or solid shell.",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep to offset.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Offset Distance", "D", "Distance to offset brep.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Solid", "S", "True to output a sold offset with walls.", GH_ParamAccess.item, false);
            pManager.AddBooleanParameter("Sharp Edges", "E", "True to output sharp edges. False to round edges.", GH_ParamAccess.item, true);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for offset. Default is document tolerance", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Offset", "O", "Offset results.", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public List<Brep> Offset { get; set; }
        }

        private static SolveResults ComputeOffset(Brep brep, double offset, bool solid, bool sharp, double tolerance)
        {
            SolveResults results = new SolveResults();

            List<Brep> offsetBrep = new List<Brep>();
            if (offset != 0)
            {
                offsetBrep.AddRange(Brep.CreateOffsetBrep(brep, offset, solid, sharp, tolerance, out Brep[] outBlends, out Brep[] outWalls));
                foreach(Brep offsetItem in offsetBrep)
                {
                    if (offsetItem.SolidOrientation == BrepSolidOrientation.Inward)
                    {
                        offsetItem.Flip();
                    }
                }
            }
            else
            {
                offsetBrep.Add(brep);
            }

            results.Offset = offsetBrep;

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
                //if(!DA.GetData(0, ref brep)) return;

                double offset = 0.0;
                //DA.GetData(1, ref offset);

                bool solid = false;
                //DA.GetData(2, ref solid);

                bool sharp = true;
                //DA.GetData(3, ref sharp);

                double tolerance = 0.001;
                //DA.GetData(4, ref tolerance);

                Task<SolveResults> task = null;
                if (DA.GetData(0, ref brep) && DA.GetData(1, ref offset) && DA.GetData(2, ref solid) && DA.GetData(3, ref sharp) && DA.GetData(4, ref tolerance))
                {
                    task = Task.Run(() => ComputeOffset(brep, offset, solid, sharp, tolerance), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                Brep brep = null;
                if (!DA.GetData(0, ref brep)) return;

                double offset = 0.0;
                if(!DA.GetData(1, ref offset)) return;

                bool solid = false;
                if(!DA.GetData(2, ref solid)) return;

                bool sharp = true;
                if(!DA.GetData(3, ref sharp)) return;

                double tolerance = 0.001;
                if(!DA.GetData(4, ref tolerance)) return;

                result = ComputeOffset(brep, offset, solid, sharp, tolerance);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Offset);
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
                return Properties.Resource.OffsetBrep;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("6cdef47f-ee3e-4c25-98fc-35c7e49ff3bd"); }
        }
    }
}