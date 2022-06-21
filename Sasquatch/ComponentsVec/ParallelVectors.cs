using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ParallelVectors : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ParallelVectors class.
        /// </summary>
        public ParallelVectors()
          : base("Are Vectors Parallel", "Parallel",
              "Checks if two vectors are parallel",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddVectorParameter("Vector 1", "V1", "First vector to check against.", GH_ParamAccess.item);
            pManager.AddVectorParameter("Vector 2", "V2", "Second vector to check against.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Angle Tolerance", "A", "Angle tolerance in radians. Defaulst is document tolerance * 0.1", GH_ParamAccess.item, DocumentAngleTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Relation", "R", "Relationship of vectors. 1 if parallel and co-directional. -1 if parallel but in opposite directions. 0 if not parallel", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var v1 = Vector3d.Unset;
            if(!DA.GetData(0, ref v1)) return;

            var v2 = Vector3d.Unset;
            if(!DA.GetData(1, ref v2)) return;

            double aTol = 0.01;
            if(!DA.GetData(2, ref aTol)) return;

            int relation = v1.IsParallelTo(v2, aTol);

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
                return Properties.Resource.ParallelVectors;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("7aa47a7f-0efb-48df-ab80-37445412b4af"); }
        }
    }
}