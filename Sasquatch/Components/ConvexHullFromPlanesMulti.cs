using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class ConvexHullFromPlanesMulti : GH_TaskCapableComponent<ConvexHullFromPlanesMulti.SolveResults>
    {
        /// <summary>
        /// Each implementation of GH_Component must provide a public 
        /// constructor without any arguments.
        /// Category represents the Tab in which the component will appear, 
        /// Subcategory the panel. If you use non-existing tab or panel names, 
        /// new tabs/panels will automatically be created.
        /// </summary>
        public ConvexHullFromPlanesMulti()
          : base("3D Convex Hull From Planes", "ConvHullPlMulti",
              "Brep convex hull from a collection of Planes",
              "Sasquatch", "Shape Edit")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPlaneParameter("Planes", "P", "Planes defining hull", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolerance", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddNumberParameter("Angle Tolerance", "A", "Angle tolerance in radians", GH_ParamAccess.item, DocumentAngleTolerance() * 0.1);
            pManager.AddBooleanParameter("Negative Direction", "D", "True to compute convex hull in negative direction to all planes. False for positive", GH_ParamAccess.item, true);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Vertices", "V", "Vertices of hull by face", GH_ParamAccess.list);
            pManager.AddBrepParameter("Hull", "H", "Convex hull boundary", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public Brep[] Hull { get; set; }
            public List<Point3d> Intersections { get; set; }
        }

        private static SolveResults ComputeHull(List<Plane> planes, double tolerance, double angleTolerance, bool negativeDirection)
        {
            SolveResults result = new SolveResults();
            Hull myHull = new Hull(planes, tolerance, angleTolerance, negativeDirection);
            result.Hull = myHull.Geometry;
            result.Intersections = IntersectionPoint.ToPoint3d(myHull.Intersections);
            return result;
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object can be used to retrieve data from input parameters and 
        /// to store data in output parameters.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            if (InPreSolve) {
                List<Plane> planes = new List<Plane>();
                //if(!DA.GetDataList(0, planes)) return;

                double tol = new double();
                //DA.GetData(1, ref tol);

                double aTol = new double();
                //DA.GetData(2, ref aTol);

                bool direction = new bool();
                //DA.GetData(3, ref direction);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, planes) && DA.GetData(1, ref tol) && DA.GetData(2, ref aTol) && DA.GetData(3, ref direction))
                {
                    task = Task.Run(() => ComputeHull(planes, tol, aTol, direction), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if(!GetSolveResults(DA, out SolveResults result))
            {
                List<Plane> planes = new List<Plane>();
                if(!DA.GetDataList(0, planes)) return;

                double tol = new double();
                if(!DA.GetData(1, ref tol)) return;

                double aTol = new double();
                if(!DA.GetData(2, ref aTol)) return;

                bool direction = new bool();
                if(!DA.GetData(3, ref direction)) return;

                result = ComputeHull(planes, tol, aTol, direction);
            }

            if(result != null)
            {
                DA.SetDataList(0, result.Intersections);
                DA.SetDataList(1, result.Hull);
            }
        }

        /// <summary>
        /// Provides an Icon for every component that will be visible in the User Interface.
        /// Icons need to be 24x24 pixels.
        /// </summary>
        protected override System.Drawing.Bitmap Icon
        {
            get
            {
                // You can add image files to your project resources and access them like this:
                //return Resources.IconForThisComponent;
                return Properties.Resource.ConvexHullPlanes;
            }
        }

        /// <summary>
        /// Each component must have a unique Guid to identify it. 
        /// It is vital this Guid doesn't change otherwise old ghx files 
        /// that use the old ID will partially fail during loading.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("514120af-760a-42e1-87cc-3c6ae0171727"); }
        }

        public class Hull
        {
            public List<Plane> Planes;
            public List<IntersectionPoint> Intersections;
            public Brep[] Geometry;

            public Hull(List<Plane> planes, double tolerance, double angleTolerance, bool negativeDirection)
            {
                List<Plane> myPlanes = Hull.RemoveCoPlanar(planes, tolerance, angleTolerance);
                List<IntersectionPoint> myIntersections = Hull.FindIntersections(myPlanes, angleTolerance);
                myIntersections = Hull.RemoveOutside(myPlanes, myIntersections, tolerance, negativeDirection);

                this.Planes = myPlanes;
                this.Intersections = myIntersections;

                List<List<Point3d>> pointsByPlane = new List<List<Point3d>>();
                foreach (Plane plane in myPlanes)
                {
                    pointsByPlane.Add(new List<Point3d>());
                }
                foreach (IntersectionPoint intersection in myIntersections)
                {
                    pointsByPlane[myPlanes.IndexOf(intersection.PlaneA)].Add(intersection.Point);
                    pointsByPlane[myPlanes.IndexOf(intersection.PlaneB)].Add(intersection.Point);
                    pointsByPlane[myPlanes.IndexOf(intersection.PlaneC)].Add(intersection.Point);
                }

                List<Brep> faces = new List<Brep>();

                for (int i = 0; i < pointsByPlane.Count; i++)
                {
                    if (pointsByPlane[i].Count > 2)
                    {
                        Brep[] tempFaces = Brep.CreatePlanarBreps(OrderPointsToPolyline(pointsByPlane[i], myPlanes[i], tolerance*0.1).ToPolylineCurve(), tolerance);
                        if (tempFaces != null)
                        {
                            faces.AddRange(tempFaces);
                        }
                    }
                }

                this.Geometry = Brep.JoinBreps(faces, tolerance);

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

            private static List<IntersectionPoint> FindIntersections(List<Plane> testPlanes, double angleTolerance)
            {
                List<Plane> planes = new List<Plane>(testPlanes);
                List<IntersectionPoint> intersections = new List<IntersectionPoint>();

                for (int i = 0; i < planes.Count - 2; i++)
                {
                    for (int j = i + 1; j < planes.Count - 1; j++)
                    {
                        if (planes[i].Normal.IsParallelTo(planes[j].Normal, angleTolerance) == 0)
                        {
                            for (int k = j + 1; k < planes.Count; k++)
                            {
                                if (planes[j].Normal.IsParallelTo(planes[k].Normal, angleTolerance) == 0)
                                {
                                    bool exists = Rhino.Geometry.Intersect.Intersection.PlanePlanePlane(planes[i], planes[j], planes[k], out Point3d xPoint);
                                    if (exists == true)
                                    {
                                        IntersectionPoint intPoint = new IntersectionPoint(planes[i], planes[j], planes[k], xPoint);
                                        intersections.Add(intPoint);
                                    }
                                }
                            }
                        }
                    }
                }
                return intersections;
            }

            private static List<IntersectionPoint> RemoveOutside(List<Plane> testPlanes, List<IntersectionPoint> testPoints, double tolerance, bool negativeDirection)
            {
                List<IntersectionPoint> intersections = new List<IntersectionPoint>(testPoints);
                List<IntersectionPoint> tempIntersections = new List<IntersectionPoint>(testPoints);
                foreach (IntersectionPoint intersection in intersections)
                {
                    List<Plane> planes = new List<Plane>(testPlanes);
                    planes.Remove(intersection.PlaneA);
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

            //Unused
            private static Polyline ConvexHullFace(List<Point3d> hullPoints, Plane refPlane)
            {
                Grasshopper.Kernel.Geometry.Node2List nodes = new Grasshopper.Kernel.Geometry.Node2List();
                for (int i = 0; i < hullPoints.Count; i++)
                {
                    refPlane.ClosestParameter(hullPoints[i], out double nx, out double ny);
                    nodes.Append(new Grasshopper.Kernel.Geometry.Node2(nx, ny));
                }
                nodes.RenumberNodes();
                List<int> nodeList = new List<int>();
                Grasshopper.Kernel.Geometry.ConvexHull.Solver.Compute(nodes, nodeList);

                for (int i = 0; i < nodeList.Count; i++)
                {
                    nodeList[i] = nodes[nodeList[i]].tag;
                }
                Polyline hullBorder = new Polyline
                {
                    Capacity = nodeList.Count
                };

                for (int i = 0; i < nodeList.Count; i++)
                {
                    hullBorder.Add(hullPoints[nodeList[i]]);
                }

                hullBorder.Add(hullBorder[0]);

                return hullBorder;
            }

            private static Polyline OrderPointsToPolyline(List<Point3d> points, Plane refPlane, double tolerance)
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

                hullBorder.DeleteShortSegments(tolerance);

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
    }
}