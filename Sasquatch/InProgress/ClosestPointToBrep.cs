using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ClosestPointToBrep : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ClosestPointToBrep class.
        /// </summary>
        public ClosestPointToBrep()
          : base("Closest Point to Brep", "ClosestPtToB",
              "Finds the closest point to a Brep from a set of points.",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Cloud of points to search.", GH_ParamAccess.list);
            pManager.AddBrepParameter("Brep", "B", "Brep to search from.", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Index", "I", "Index of point in point cloud.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var pts = new List<Point3d>();
            if (!DA.GetDataList(0, pts)) return;

            Brep b = null;
            if (!DA.GetData(1, ref b)) return;

            var bb = b.GetBoundingBox(true);
            var minPt = bb.Min;
            var maxPt = bb.Max;

            var checkPts = new List<Point3d>();
            var outsidePts = new List<Point3d>(pts);
            var closestOutside = new List<Point3d>();

            foreach (var pt in pts)
            {
                if (bb.Contains(pt))
                {
                    checkPts.Add(pt);
                    outsidePts.Remove(pt);
                }
            }

            if (checkPts.Count == 0 && outsidePts.Count > 0)
            {
                checkPts.AddRange(outsidePts);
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
            get { return new Guid("173ba1c3-7652-4ec1-aefb-42ed68f80d23"); }
        }
    }
}