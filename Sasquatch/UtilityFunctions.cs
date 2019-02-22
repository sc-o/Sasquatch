using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    static class UtilityFunctions
    {
        public static List<Plane> CullCoPlanar(List<Plane> planes, double tolerance, double angleTolerance, bool cullOpposite)
        {
            int i = 0;
            while (i < planes.Count)
            {
                int j = i + 1;
                while(j < planes.Count)
                {
                    int relation = CoPlanar(planes[i], planes[j], tolerance, angleTolerance);
                    if (relation == 1 || (cullOpposite && relation == -1))
                    {
                        planes.RemoveAt(j);
                    }
                    else
                    {
                        j++;
                    }
                }
                i++;
            }
            return planes;
        }

        public static int CoPlanar(Plane plane1, Plane plane2, double tolerance, double angleTolerance)
        {
            //returns 1 if co-planar, -1 if co-planar but in opposite directions, or 0 if not co-planar.
            int relation = plane1.ZAxis.IsParallelTo(plane2.ZAxis, angleTolerance);
            if (relation == 1 || relation == -1)
            {
                if (Math.Abs(plane1.DistanceTo(plane2.Origin)) > tolerance)
                {
                    relation = 0;
                }
            }

            return relation;
        }

        public static bool PointInBrep(Brep brep, Point3d point, double tolerance, double angleTolerance)
        {
            Vector3d projectionVector = Vector3d.XAxis;
            var brepList = new List<Brep>();
            var pointList = new List<Point3d>();
            brepList.Add(brep);
            pointList.Add(point);

            int maxTries = 90;
            double rotation = (2 * Math.PI) / maxTries;
            int count = 0;
            bool success = false;
            bool inside = false;
            Point3d closestPt = Point3d.Unset;

            while (!success || count < maxTries)
            {
                var interPts = Intersection.ProjectPointsToBreps(brepList, pointList, projectionVector, tolerance);
                if (interPts.Length == 0) break;


                if (interPts.Length == 1) {
                    closestPt = interPts[0];
                }

                if(interPts.Length > 1)
                {
                    var interPtsList = new Rhino.Collections.Point3dList(interPts);
                    closestPt = interPtsList[interPtsList.ClosestIndex(point)];
                }

                brep.ClosestPoint(closestPt, out Point3d outPt, out ComponentIndex ci, out double s, out double t, 0, out Vector3d normal);
                if(ci.ComponentIndexType == ComponentIndexType.BrepFace)
                {
                    double angle = Vector3d.VectorAngle(projectionVector, normal);
                    if (Math.Abs(angle - Math.PI / 2) > angleTolerance)
                    {
                        success = true;
                        if(angle < Math.PI / 2)
                        {
                            inside = true;
                        }
                    }
                    else
                    {
                        projectionVector.Rotate(rotation, Vector3d.ZAxis);
                    }
                }
                else
                {
                    projectionVector.Rotate(rotation, Vector3d.ZAxis);
                }
            }

            return inside;
        }
    }
}
