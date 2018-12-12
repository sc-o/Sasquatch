using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ParallelPlanes : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ParallelPlanes class.
        /// </summary>
        public ParallelPlanes()
          : base("Are Planes Parallel", "Parallel",
              "Checks if two planes are parallel",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Plane 1", "P1", "First plane to check against.", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane 2", "P2", "Second plane to check against.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Angle Tolerance", "A", "Angle tolerance in radians. Defaulst is document tolerance * 0.1", GH_ParamAccess.item, DocumentAngleTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Relation", "R", "Relationship of planes. 1 if parallel and co-directional. -1 if parallel but in opposite directions. 0 if not parallel", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Plane p1 = Plane.Unset;
            if(!DA.GetData(0, ref p1)) return;

            Plane p2 = Plane.Unset;
            if(!DA.GetData(1, ref p2)) return;

            double aTol = 0.01;
            if(!DA.GetData(2, ref aTol)) return;

            int relation = p1.ZAxis.IsParallelTo(p2.ZAxis, aTol);

            DA.SetData(0, relation);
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
                return Properties.Resource.ParallelPlanes;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("bb6f0822-8191-4a38-b333-d99977a07f1e"); }
        }
    }
}