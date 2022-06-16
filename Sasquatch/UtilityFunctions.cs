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

        public static bool PointInBrep(Brep brep, Point3d point, double tolerance, double angleTolerance, bool strictlyIn)
        {
            Vector3d projectionVector = Vector3d.XAxis;
            Vector3d startVector = Vector3d.XAxis;
            var brepList = new List<Brep>();
            var pointList = new List<Point3d>();
            brepList.Add(brep);
            pointList.Add(point);

            int maxTries = 100;
            int triesBeforeRotation = 10;
            double rotation = (2 * Math.PI) / maxTries;
            double rotation1 = (2 * Math.PI) / triesBeforeRotation;
            double rotation2 = (2 * Math.PI) / (maxTries/triesBeforeRotation);
            int count = 0;
            bool success = false;
            bool inside = false;
            Point3d closestPt = Point3d.Unset;

            while (!success && count < maxTries)
            {
                if (brep.ClosestPoint(point).DistanceTo(point) < tolerance)
                {
                    success = true;
                    if (strictlyIn)
                    {
                        break;
                    }

                    else
                    {
                        inside = true;
                        break;
                    }
                }
                else
                {

                    var interPts = Intersection.ProjectPointsToBreps(brepList, pointList, projectionVector, tolerance);
                    //var interPts = Intersection.RayShoot(new Ray3d(point, projectionVector), brepList, 1);
                    if (interPts == null || interPts.Length == 0)
                    {
                        success = true;
                        break;
                    }

                    //else closestPt = interPts[0];

                    
                    if (interPts.Length == 1) {
                        closestPt = interPts[0];
                    }

                    if(interPts.Length > 1)
                    {
                        var interPtsList = new Rhino.Collections.Point3dList(interPts);
                        closestPt = interPtsList[interPtsList.ClosestIndex(point)];
                    }

                    var dir = new Vector3d(Point3d.Subtract(closestPt, point));
                    brep.ClosestPoint(closestPt, out Point3d outPt, out ComponentIndex ci, out double s, out double t, 0, out Vector3d normal);
                    if (ci.ComponentIndexType == ComponentIndexType.BrepFace)
                    {
                        double angle = Vector3d.VectorAngle(dir, normal);
                        if (Math.Abs(angle - Math.PI / 2) > angleTolerance)
                        {
                            success = true;
                            if (angle < Math.PI / 2)
                            {
                                inside = true;
                            }
                        }
                        else
                        {
                            var rotationAxis = Vector3d.CrossProduct(projectionVector, normal);
                            projectionVector.Rotate(rotation, Vector3d.ZAxis);
                        }
                    }
                    else if (ci.ComponentIndexType == ComponentIndexType.BrepEdge)
                    {
                        var rotationAxis = normal;
                        projectionVector.Rotate(rotation, rotationAxis);
                    }
                    else
                    {
                        projectionVector.Rotate(rotation, Vector3d.ZAxis);
                    }
                }
                count++;
            }

            return inside;
        }

        public enum Relation
        {
            None = -1,
            Inside,
            Intersecting,
            Outside
        }

        public static Relation BrepBrep(Brep brep, BoundingBox bbox, Brep b2, BoundingBox bbox2)
        {
            BoundingBox boundingBox = bbox2;
            if (!Excludes(bbox, boundingBox))
            {
                Intersection.BrepBrep(brep, b2, 0.0001, out Curve[] array, out Point3d[] array2);
                if (array != null && array.Length > 0)
                {
                    return Relation.Intersecting;
                }
                if (array2 != null && array2.Length > 0)
                {
                    return Relation.Intersecting;
                }
                if (!brep.IsPointInside(b2.Edges[0].PointAtStart, 1E-05, false))
                //if (!UtilityFunctions.PointInBrep(brep, b2.Edges[0].PointAtStart, 1E-05, 0.001, true))
                {
                    return Relation.Outside;
                }
                return Relation.Inside;
            }
            return Relation.Outside;
        }

        public static bool Excludes(BoundingBox b0, BoundingBox b1)
        {
            Point3d val = b1.Max;
            double x = val.X;
            val = b0.Min;
            if (!(x < val.X))
            {
                val = b1.Min;
                double x2 = val.X;
                val = b0.Max;
                if (!(x2 > val.X))
                {
                    val = b1.Max;
                    double y = val.Y;
                    val = b0.Min;
                    if (!(y < val.Y))
                    {
                        val = b1.Min;
                        double y2 = val.Y;
                        val = b0.Max;
                        if (!(y2 > val.Y))
                        {
                            val = b1.Max;
                            double z = val.Z;
                            val = b0.Min;
                            if (!(z < val.Z))
                            {
                                val = b1.Min;
                                double z2 = val.Z;
                                val = b0.Max;
                                if (!(z2 > val.Z))
                                {
                                    return false;
                                }
                                return true;
                            }
                            return true;
                        }
                        return true;
                    }
                    return true;
                }
                return true;
            }
            return true;
        }

        public static Point3d Tween2Points(Point3d p1, Point3d p2, double ratio)
        {
            double x = p1.X + ((p2.X - p1.X) * ratio);
            double y = p1.Y + ((p2.Y - p1.Y) * ratio);
            double z = p1.Z + ((p2.Z - p1.Z) * ratio);

            return new Point3d(x, y, z);
        }

        public static Vector3d Tween2Vectors(Vector3d v1, Vector3d v2, double ratio)
        {
            double x = v1.X + ((v2.X - v1.X) * ratio);
            double y = v1.Y + ((v2.Y - v1.Y) * ratio);
            double z = v1.Z + ((v2.Z - v1.Z) * ratio);

            return new Vector3d(x, y, z);
        }

        public static Plane Tween2Planes(Plane p1, Plane p2, double ratio)
        {
            Point3d origin = Tween2Points(p1.Origin, p2.Origin, ratio);
            Vector3d normal = Tween2Vectors(p1.Normal, p2.Normal, ratio);
            Vector3d xAxis = Tween2Vectors(p1.XAxis, p2.XAxis, ratio);

            if (!normal.IsZero)
            {
                Plane tween = new Plane(origin, normal);
            
                if (!xAxis.IsZero)
                {
                    double angle = Vector3d.VectorAngle(tween.XAxis, xAxis, tween);
                    tween.Rotate(angle, tween.ZAxis);
                }

                return tween;
            }

            else
            {
                return Plane.Unset;
            }
        }

        public static List<Boolean> CullCoVertices(List<List<Point3d>> vertPoints, double tol)
        {
            var tfValues = new List<Boolean>();

            for (int i = 0; i < vertPoints.Count; i++)
            {

                tfValues.Add(false);

            }

            for (int i = 0; i < vertPoints.Count; i++)//sorting
            {

                for (int k = 0; k < vertPoints[i].Count - 1; k++)
                {

                    if (vertPoints[i][k].X > vertPoints[i][k + 1].X)
                    {

                        var tempPt = new Point3d();
                        tempPt = vertPoints[i][k + 1];
                        vertPoints[i][k + 1] = vertPoints[i][k];
                        vertPoints[i][k + 1] = tempPt;

                    }
                    else if (vertPoints[i][k].X == vertPoints[i][k + 1].X)
                    {

                        if (vertPoints[i][k].Y > vertPoints[i][k + 1].Y)
                        {

                            var tempPt = new Point3d();
                            tempPt = vertPoints[i][k + 1];
                            vertPoints[i][k + 1] = vertPoints[i][k];
                            vertPoints[i][k + 1] = tempPt;

                        }
                        else if (vertPoints[i][k].Y == vertPoints[i][k + 1].Y)
                        {

                            if (vertPoints[i][k].Z > vertPoints[i][k + 1].Z)
                            {

                                var tempPt = new Point3d();
                                tempPt = vertPoints[i][k + 1];
                                vertPoints[i][k + 1] = vertPoints[i][k];
                                vertPoints[i][k + 1] = tempPt;

                            }

                        }

                    }

                }

            }


            for (int i = 0; i < vertPoints.Count - 1; i++)
            {

                for (int j = i + 1; j < vertPoints.Count; j++)
                {

                    if (tfValues[i] == true)
                    {



                    }

                    else if (vertPoints[i].Count != vertPoints[j].Count)
                    {



                    }

                    else if (vertPoints[i].Count == vertPoints[j].Count)
                    {

                        Boolean check = true;

                        for (int k = 0; k < vertPoints[i].Count; k++)
                        {

                            if (check == true)
                            {

                                if (Math.Abs(vertPoints[i][k].DistanceTo(vertPoints[j][k])) <= tol)
                                {

                                    check = true;

                                }
                                else
                                {

                                    check = false;
                                    break;

                                }

                            }

                        }

                        if (check == true)
                        {

                            tfValues[j] = true;

                        }

                    }

                }

            }

            return tfValues;

        }
    }
}
