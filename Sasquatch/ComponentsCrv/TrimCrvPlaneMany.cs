using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class TrimCrvPlaneMany : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the TrimCrvPlane class.
        /// </summary>
        public TrimCrvPlaneMany()
          : base("Trim Curve with Many Planes", "TrimCrvPlMany",
              "Trims a curve using a set of planes",
              "Sasquatch", "Curve")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve", "C", "Curve to trim", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Planes", "P", "Planes to trim with", GH_ParamAccess.list);
            pManager.AddBooleanParameter("Plane Direction", "D", "True keeps geometry in negative direction of plane, False keeps geometry in positive direction.", GH_ParamAccess.item, true);
            pManager.AddBooleanParameter("Keep relative to all planes", "R", "True keeps geometry in positive/negative direction to all planes. False keeps geometry in positive/negative direction to closest 2 planes", GH_ParamAccess.item, true);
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

            List<Plane> planes = new List<Plane>();
            if (!DA.GetDataList(1, planes)) return;

            bool dir = true;
            if (!DA.GetData(2, ref dir)) return;

            bool rel = true;
            if (!DA.GetData(3, ref rel)) return;

            double tol = 0.001;
            if (!DA.GetData(4, ref tol)) return;

            List<Curve> remainingCurves = new List<Curve>();

            //Keep geometry in positive/negative direction to all planes
            if (rel)
            {
                remainingCurves.Add(curve);

                foreach (Plane plane in planes)
                {
                    List<Curve> keptCurves = new List<Curve>();

                    foreach (Curve remainingCurve in remainingCurves)
                    {
                        List<Curve> tempCurves = new List<Curve>();
                        CurveIntersections intersects = Intersection.CurvePlane(remainingCurve, plane, tol);
                        List<double> ps = new List<double>();
                        if (intersects != null && intersects.Count > 0)
                        {
                            foreach (IntersectionEvent intersect in intersects)
                            {
                                ps.Add(intersect.ParameterA);
                            }
                            tempCurves.AddRange(remainingCurve.Split(ps));
                        }
                        else
                        {
                            tempCurves.Add(remainingCurve);
                        }

                        
                        foreach(Curve tempCurve in tempCurves)
                        {
                            var dist = plane.DistanceTo(tempCurve.PointAtNormalizedLength(0.5));
                            if (dir && dist > tol || !dir && dist < -tol)
                            {
                                keptCurves.Add(tempCurve);
                            }
                        }
                    }

                    remainingCurves = keptCurves;
                }
            }
            //keep geometry in positive/negative direction to closest 2 planes
            else
            {
                List<double> ps = new List<double>();

                //find all intersection parameters
                foreach (Plane plane in planes)
                {
                    CurveIntersections intersects = Intersection.CurvePlane(curve, plane, tol);
                   
                    if (intersects != null && intersects.Count > 0)
                    {
                        foreach (IntersectionEvent intersect in intersects)
                        {
                            ps.Add(intersect.ParameterA);
                        }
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

                var keptCurves = new List<Curve>();

                for(int i = 0; i<splitCurves.Count; i++)
                {
                    var midPt = splitCurves[i].PointAtNormalizedLength(0.5);

                    //for first and last curves only find closest plane
                    if (i == 0 || i == splitCurves.Count-1 || planes.Count <= 1)
                    {
                        var firstClosest = new Tuple<Plane, double>(Plane.Unset, 0);
                        foreach(Plane plane in planes)
                        {
                            double dist = plane.DistanceTo(midPt);
                            if (firstClosest.Item1 == Plane.Unset || Math.Abs(dist) < Math.Abs(firstClosest.Item2))
                            {
                                firstClosest = new Tuple<Plane, double>(plane, dist);
                            }
                        }

                        //Keep curve if it is on correct side of the plane
                        if((dir && firstClosest.Item2 > tol) || (!dir && firstClosest.Item2 < -tol))
                        {
                            keptCurves.Add(splitCurves[i]);
                        }
                    }
                    else
                    {
                        var firstClosest = new Tuple<Plane, double>(Plane.Unset, 0);
                        var secondClosest = new Tuple<Plane, double>(Plane.Unset, 0);

                        foreach(Plane plane in planes)
                        {
                            double dist = plane.DistanceTo(midPt);
                            if(secondClosest.Item1 == Plane.Unset || Math.Abs(dist) < Math.Abs(secondClosest.Item2))
                            {
                                secondClosest = new Tuple<Plane, double>(plane, dist);
                            }
                            if(firstClosest.Item1 == Plane.Unset || Math.Abs(dist) < Math.Abs(firstClosest.Item2))
                            {
                                secondClosest = new Tuple<Plane, double>(firstClosest.Item1, firstClosest.Item2);
                                firstClosest = new Tuple<Plane, double>(plane, dist);
                            }
                        }

                        if((dir && firstClosest.Item2 > tol && secondClosest.Item2 > tol) || (!dir && firstClosest.Item2 < -tol && secondClosest.Item2 < -tol))
                        {
                            keptCurves.Add(splitCurves[i]);
                        }
                    }
                }

                remainingCurves = keptCurves;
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
                return Properties.Resource.TrimCurvePlaneMany;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("a7021e65-a5d3-4a86-b5e0-096694aae0ee"); }
        }
    }
}