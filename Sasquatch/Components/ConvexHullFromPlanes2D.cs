using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ConvexHullFromPlanes2D : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the ConvexHullFromPlanes2D class.
        /// </summary>
        public ConvexHullFromPlanes2D()
          : base("2D Convex Hull From Planes", "2DConvexHullPl",
              "2D convex hull bounded by planes",
              "Sasquatch", "Curve")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Base Plane", "B", "Base plane of convex hull.", GH_ParamAccess.item, Plane.WorldXY);
            pManager.AddPlaneParameter("Edge Planes", "P", "Plane defining hull bounds. Must be intersecting the base plane.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Optional absolute tolerance control. Defaults to document tolerance. Typically leave this unchanged", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddNumberParameter("Angle Tolerance", "A", "Optional angle tolerance in radians. Defaults to 1/10 document tolerance. Typically leave this unchanged", GH_ParamAccess.item, DocumentAngleTolerance() * 0.1);
            pManager.AddBooleanParameter("Negative Direction", "D", "True to compute convex hull in negative direction to edge planes. False for positive", GH_ParamAccess.item, true);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Vertices", "V", "Vertices of hull.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Boundary Curve", "C", "Boundary curve of hull.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var basePlane = new Plane();
            if(!DA.GetData(0, ref basePlane)) return;

            var edgePlanes = new List<Plane>();
            if(!DA.GetDataList(1, edgePlanes)) return;

            var tol = new double();
            if(!DA.GetData(2, ref tol)) return;

            var angleTol = new double();
            if(!DA.GetData(3, ref angleTol)) return;

            var direction = new bool();
            if(!DA.GetData(4, ref direction)) return;

            Hull myHull = new Hull(basePlane, edgePlanes, tol, angleTol, direction);

            DA.SetDataList(0, myHull.Intersections);
            DA.SetData(1, myHull.Geometry.ToPolylineCurve());
        }

        public class Hull
        {
            public List<Plane> Planes;
            public List<Point3d> Intersections;
            public Polyline Geometry;

            public Hull(Plane basePlane, List<Plane> planes, double tolerance, double angleTolerance, bool negativeDirection)
            {
                List<Plane> myPlanes = Hull.RemoveCoPlanar(planes, tolerance, angleTolerance);
                List<IntersectionPoint> myIntersections = Hull.FindIntersections(basePlane, myPlanes, angleTolerance);
                myIntersections = Hull.RemoveOutside(myPlanes, myIntersections, tolerance, negativeDirection);

                this.Planes = myPlanes;

                var xPts = IntersectionPoint.ToPoint3d(myIntersections);
                var pLine = Hull.OrderPointsToPolyline(xPts, basePlane);

                this.Intersections = xPts;
                this.Geometry = pLine;

            }

            private static List<Plane> RemoveCoPlanar(List<Plane> testPlanes, double tolerance, double angleTolerance)
            {
                List<Plane> planes = new List<Plane>(testPlanes);
                List<int> coPlanarIndex = new List<int>();

                for (int i = 0; i < planes.Count - 1; i++)
                {
                    for (int j = i + 1; j < planes.Count; j++)
                    {
                        if (Math.Abs(planes[i].DistanceTo(planes[j].Origin)) < tolerance && planes[i].Normal.IsParallelTo(planes[j].Normal, angleTolerance) == 1 && coPlanarIndex.Contains(i) == false)
                        {
                            coPlanarIndex.Add(i);
                        }
                    }
                }

                coPlanarIndex.Sort();
                coPlanarIndex.Reverse();
                //IEnumerable<int> distinctCoPlanar = coPlanarIndex.Distinct();
                foreach (int i in coPlanarIndex)
                {
                    planes.RemoveAt(i);
                }

                return planes;

            }

            private static List<IntersectionPoint> FindIntersections(Plane basePlane, List<Plane> testPlanes, double angleTolerance)
            {
                List<Plane> planes = new List<Plane>(testPlanes);
                List<IntersectionPoint> intersections = new List<IntersectionPoint>();

                //for (int i = 0; i < planes.Count - 2; i++)
                //{
                    for (int j = 0; j < planes.Count - 1; j++)
                    {
                        if (basePlane.Normal.IsParallelTo(planes[j].Normal, angleTolerance) == 0)
                        {
                            for (int k = j + 1; k < planes.Count; k++)
                            {
                                if (planes[j].Normal.IsParallelTo(planes[k].Normal, angleTolerance) == 0)
                                {
                                    bool exists = Rhino.Geometry.Intersect.Intersection.PlanePlanePlane(basePlane, planes[j], planes[k], out Point3d xPoint);
                                    if (exists == true)
                                    {
                                        IntersectionPoint intPoint = new IntersectionPoint(basePlane, planes[j], planes[k], xPoint);
                                        intersections.Add(intPoint);
                                    }
                                }
                            }
                        }
                    }
                //}
                return intersections;
            }

            private static List<IntersectionPoint> RemoveOutside(List<Plane> testPlanes, List<IntersectionPoint> testPoints, double tolerance, bool negativeDirection)
            {
                List<IntersectionPoint> intersections = new List<IntersectionPoint>(testPoints);
                List<IntersectionPoint> tempIntersections = new List<IntersectionPoint>(testPoints);
                foreach (IntersectionPoint intersection in intersections)
                {
                    List<Plane> planes = new List<Plane>(testPlanes);
                    //planes.Remove(intersection.PlaneA);
                    planes.Remove(intersection.PlaneB);
                    planes.Remove(intersection.PlaneC);
                    foreach (Plane plane in planes)
                    {
                        double dist = plane.DistanceTo(intersection.Point);
                        if (negativeDirection == false)
                        {
                            dist = dist * -1;
                        }
                        if (dist > 0 + tolerance)
                        {
                            tempIntersections.Remove(intersection);
                            break;
                        }
                    }
                }
                intersections = new List<IntersectionPoint>(tempIntersections);
                return intersections;
            }

            private static Polyline OrderPointsToPolyline(List<Point3d> points, Plane refPlane)
            {
                Point3d[] orderedPoints = points.ToArray();
                Plane projectionPlane = new Plane(refPlane);

                double avgX = 0;
                double avgY = 0;
                double avgZ = 0;
                double count = orderedPoints.Length;

                foreach (Point3d point in orderedPoints)
                {
                    avgX += point.X / count;
                    avgY += point.Y / count;
                    avgZ += point.Z / count;
                }

                projectionPlane.Origin = new Point3d(avgX, avgY, avgZ);
                List<double> polarAngle = new List<double>();

                foreach (Point3d point in orderedPoints)
                {
                    projectionPlane.ClosestParameter(point, out double u, out double v);
                    polarAngle.Add(Math.Atan2(v, u));
                }

                Array.Sort(polarAngle.ToArray(), orderedPoints);

                Polyline hullBorder = new Polyline(orderedPoints)
                {
                    orderedPoints[0]
                };

                return hullBorder;
            }

        }

        public class IntersectionPoint
        {
            public Point3d Point;
            public Plane PlaneA;
            public Plane PlaneB;
            public Plane PlaneC;

            public IntersectionPoint(Plane myPlaneA, Plane myPlaneB, Plane myPlaneC, Point3d myPoint)
            {
                this.PlaneA = myPlaneA;
                this.PlaneB = myPlaneB;
                this.PlaneC = myPlaneC;
                this.Point = myPoint;
            }

            public static List<Point3d> ToPoint3d(List<IntersectionPoint> myPoints)
            {
                List<Point3d> points = new List<Point3d>();
                foreach (IntersectionPoint xPoint in myPoints)
                {
                    points.Add(xPoint.Point);
                }
                return points;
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
                return Properties.Resource.ConvexHullPlanes2d;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("2aa6909b-10cb-438a-994b-28dc59b6337d"); }
        }
    }
}