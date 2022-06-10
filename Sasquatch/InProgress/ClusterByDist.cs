using System;
using System.Collections.Generic;
using System.Linq;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino;
using Rhino.Geometry;


namespace Sasquatch.InProgress
{
    public class ClusterByDist : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ClusterByDist class.
        /// </summary>
        public ClusterByDist()
          : base("ClusterByDist", "ClusterByDist",
              "Cluster By Distance",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {

            pManager.AddPointParameter("Points", "pts", "points", GH_ParamAccess.list);
            pManager.AddNumberParameter("max distance", "maxDist", "maximum distance", GH_ParamAccess.item);

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {

            pManager.AddIntegerParameter("Point clusters", "ptClusters", "point clusters", GH_ParamAccess.list);

        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {

            var pts = new List<Point3d>();
            if (!DA.GetDataList(0, pts)) return;

            var maxDist = 0.0;
            if (!DA.GetData(1, ref maxDist))
                return;

            List<int?> groups = new List<int?>();
            List<int> searchPts = new List<int>();
            List<int> remainingPts = new List<int>();

            int lastGroup = -1;

            for (int i = 0; i < pts.Count; i++)
            {
                groups.Add(null);
                remainingPts.Add(i);
            }

            for (int i = 0; i < pts.Count; i++)
            {
                if (searchPts.Count == 0)
                {
                    searchPts.Add(remainingPts[0]);
                    remainingPts.RemoveAt(0);
                    lastGroup++;
                    groups[searchPts[0]] = lastGroup;
                }

                for (int j = 0; j < remainingPts.Count; j++)
                {
                    double dist = pts[searchPts[0]].DistanceTo(pts[remainingPts[j]]);
                    if (dist <= maxDist)
                    {
                        groups[remainingPts[j]] = lastGroup;
                        searchPts.Add(remainingPts[j]);
                        remainingPts.RemoveAt(j);
                    }
                }
                searchPts.RemoveAt(0);
            }

            var grp = new List<GH_Integer>();

            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i] == null)
                {

                    grp.Add(null);

                }
                else if (groups[i] != null)
                {

                    grp.Add(new GH_Integer((int)groups[i]));

                }

            }

            DA.SetDataList(0, grp);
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
            get { return new Guid("13E675E4-8972-4E1C-A80B-763665D81821"); }
        }
    }
}