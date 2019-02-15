using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class TrimCurvePlane : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the TrimCurvePlane class.
        /// </summary>
        public TrimCurvePlane()
          : base("Trim Curve with Plane", "TrimCrvPl",
              "Trims a curve using a planes",
              "Sasquatch", "Curve")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve", "C", "Curve to trim", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Planes", "P", "Plane to trim with", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Plane Direction", "D", "True keeps geometry in negative direction of plane, False keeps geometry in positive direction.", GH_ParamAccess.item, true);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for trimming. Default is document tolerance", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Trimmed Curves", "C", "Trimmed curves.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve curve = null;
            if (!DA.GetData(0, ref curve)) return;

            Plane plane = Plane.Unset;
            if (!DA.GetData(1, ref plane)) return;

            bool dir = true;
            if (!DA.GetData(2, ref dir)) return;

            double tol = 0.001;
            if (!DA.GetData(3, ref tol)) return;

            List<Curve> remainingCurves = new List<Curve>();

            //Find all intersection parameters
            List<double> ps = new List<double>();
            CurveIntersections intersects = Intersection.CurvePlane(curve, plane, tol);

            if (intersects != null && intersects.Count > 0)
            {
                foreach (IntersectionEvent intersect in intersects)
                {
                    ps.Add(intersect.ParameterA);
                }
            }

            //split curves and add all segments into list
            List<Curve> splitCurves = new List<Curve>();
            if (ps.Count > 0)
            {
                ps.Sort();
                splitCurves.AddRange(curve.Split(ps));
            }
            //list is 1 curve if there are no intersections
            else
            {
                splitCurves.Add(curve);
            }

            foreach(Curve splitCurve in splitCurves)
            {
                var dist = plane.DistanceTo(splitCurve.PointAtNormalizedLength(0.5));
                if (dir && dist > tol || !dir && dist < -tol)
                {
                    remainingCurves.Add(splitCurve);
                }
            }

            DA.SetDataList(0, remainingCurves);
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
                return Properties.Resource.TrimCurvePlane;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("35e2e380-775f-483f-bb93-29f8c5b8c9c3"); }
        }
    }
}