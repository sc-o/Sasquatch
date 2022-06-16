using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class CullCoVerticesCrv : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the CullCoVerticesCrv class.
        /// </summary>
        public CullCoVerticesCrv()
          : base("Cull Co-Vertices Curve", "CullCoVtx",
              "Culls all curves that share vertices.",
              "Sasquatch", "Curve")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {

            pManager.AddCurveParameter("Curves", "C", "Curves as list.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolernace. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {

            pManager.AddCurveParameter("Curves", "C", "Curves as list with duplicates removed.", GH_ParamAccess.list);
            pManager.AddBooleanParameter("If Removed", "T/F", "Boolean vales of whether or not the curve at that index was removed", GH_ParamAccess.list);

        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {

            var crvs = new List<Curve>();
            if (!DA.GetDataList(0, crvs))
            {

                return;

            }

            var tol = 0.001;
            if (!DA.GetData(1, ref tol))
            {

                return;

            }

            var culledCrvs = new List<Curve>();
            var tfValues = new List<Boolean>();
            var vertPoints = new List<List<Point3d>>();
            var crvVals = new Polyline();
            var crvValsTemp = new PolylineCurve();

            for (int i = 0; i < crvs.Count; i++)
            {

                tfValues.Add(false);
                vertPoints.Add(new List<Point3d>());

            }

            for (int i = 0; i < crvs.Count; i++)
            {

                if (crvs[i].TryGetPolyline(out crvVals) == false) { 

                    crvValsTemp = crvs[i].ToPolyline(DocumentTolerance(), DocumentAngleTolerance(), 0, double.PositiveInfinity);
                    crvVals = crvValsTemp.ToPolyline();

                }
                else
                {

                    crvs[i].TryGetPolyline(out crvVals);

                }

                for(int j = 0; j < crvVals.Count; j++)
                {

                    vertPoints[i].Add(crvVals.PointAt(j));

                }

            }

            tfValues = UtilityFunctions.CullCoVertices(vertPoints, tol);

            for (int i = 0; i < tfValues.Count; i++)
            {

                if (tfValues[i] == false)
                {

                    culledCrvs.Add(crvs[i]);

                }

            }



            DA.SetDataList(0, culledCrvs);
            DA.SetDataList(1, tfValues);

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
                return Properties.Resource.Cull_Co_Vertices_Curve;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("85dd905a-fc46-4d7d-a79b-e8d6611e0b02"); }
        }
    }
}