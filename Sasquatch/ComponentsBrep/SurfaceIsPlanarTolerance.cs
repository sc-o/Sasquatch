using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SurfaceIsPlanarTolerance : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the SurfaceIsPlanarTolerance class.
        /// </summary>
        public SurfaceIsPlanarTolerance()
          : base("Surface Is Planar Tolerance", "IsPlanar",
              "Surface planarity check with a user-controlable tolerance.",
              "Sasquatch", "Brep")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddSurfaceParameter("Surface", "S", "Surface to check", GH_ParamAccess.item);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of planar check. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Is Planar", "I", "True if surface is planar within tolerance.", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane", "P", "Surface plane if planar.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Surface srf = null;
            if(!DA.GetData(0, ref srf)) return;

            double tol = 0.001;
            if(!DA.GetData(1, ref tol)) return;

            Plane plane = Plane.Unset;
            bool planar = srf.TryGetPlane(out plane, tol);

            DA.SetData(0, planar);

            if (planar) DA.SetData(1, plane);
            else DA.SetData(1, null);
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
                return Properties.Resource.SurfaceIsPlanarTolerance;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("ee591cbb-2b05-4ad4-8f61-dfb09db822fd"); }
        }
    }
}