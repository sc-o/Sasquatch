using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class CullCoPlanar : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the CullCoPlanar class.
        /// </summary>
        public CullCoPlanar()
          : base("Cull Co-Planar", "CullCoPln",
              "Culls all co-planar planes in a list",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Planes", "P", "Planes as list.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolernace. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddAngleParameter("Angle Tolerance", "A", "Angle tolerance in radians. Default is document angle tolerance * 0.1", GH_ParamAccess.item, DocumentAngleTolerance());
            pManager.AddBooleanParameter("Cull Opposite", "O", "Cull planes that are co-planar but in opposite directions.", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPlaneParameter("Planes", "P", "List of planes with duplicates removed.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var planes = new List<Plane>();
            if(!DA.GetDataList(0, planes)) return;

            var tol = 0.001;
            if(!DA.GetData(1, ref tol)) return;

            var aTol = 0.01;
            if (!DA.GetData(2, ref aTol)) return;

            var opposite = false;
            if (!DA.GetData(3, ref opposite)) return;

            var culledPlanes = UtilityFunctions.CullCoPlanar(planes, tol, aTol, opposite);

            DA.SetDataList(0, culledPlanes);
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
                return Properties.Resource.Cull_Co_Planar;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("7ba7a173-2930-4ff8-b0b0-94e1cfb2f6db"); }
        }
    }
}