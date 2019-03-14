using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class ExtrudeToPlane : GH_TaskCapableComponent<ExtrudeToPlane.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the ExtrudeToPlane class.
        /// </summary>
        public ExtrudeToPlane()
          : base("Extrude to Plane", "ExtrudePl",
              "Extrude a curve or surface along vector until it reaches a plane.",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGeometryParameter("Shape to Extrude", "S", "Curve or Surface to extrude. Surfaces will create capped solids, curves will create open surfaces.", GH_ParamAccess.item);
            pManager.AddVectorParameter("Direction", "D", "Direction to extrude", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane 1", "P1", "Plane to extrude to", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane 2", "P2", "Optional plane opposite of P1 to extrude opposite side to", GH_ParamAccess.item);
            pManager.AddNumberParameter("Tolerance", "T", "Optional tolerance. Defaults to document tolerance", GH_ParamAccess.item, DocumentTolerance());
            pManager[3].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Extrusion", "E", "Extrusion result", GH_ParamAccess.list);
            //pManager.AddGenericParameter("Debug", "D", "Debug", GH_ParamAccess.item);
        }

        public class SolveResults
        {
            public List<Brep> Extrusion { get; set; }
            //public object Debug { get; set; }
        }

        private static SolveResults ComputeExtrusion(GeometryBase exGeo, Vector3d direction, Plane plane, Plane opposite, Double tolerance)
        {
            SolveResults results = new SolveResults();

            direction.Unitize();
            var extrudeVec = new Vector3d(direction);
            var basePlane = new Plane(Point3d.Origin, direction);

            if (exGeo != null)
            {
                var bounding = new Box(basePlane, exGeo);
                //var xform = Transform.ChangeBasis(Plane.WorldXY, basePlane);
                //var bounding = toExtrude.GetBoundingBox(xform);
                var testPoints = new List<Point3d>
                {
                    bounding.PointAt(0, 0, 0.5),
                    bounding.PointAt(0, 1, 0.5),
                    bounding.PointAt(1, 0, 0.5),
                    bounding.PointAt(1, 1, 0.5)
                };
                var testLines = new List<Line>
                {
                    new Line(testPoints[0], direction),
                    new Line(testPoints[1], direction),
                    new Line(testPoints[2], direction),
                    new Line(testPoints[3], direction)
                };

                double addDist;
                double zDom = bounding.Z.Length;
                if (zDom == 0) addDist = 0;
                else addDist = bounding.Z.Length + tolerance;

                var xForm = Transform.Identity;
                var xVec = Vector3d.Zero;

                if (opposite != Plane.Unset)
                {
                    double? oppositeParam = null;
                    Line oppositeLine = testLines[0];
                    foreach (Line testLine in testLines)
                    {
                        bool success = Intersection.LinePlane(testLine, opposite, out double tempParam);
                        if (success && (oppositeParam == null || tempParam < oppositeParam))
                        {
                            oppositeParam = tempParam;
                            oppositeLine = testLine;
                        }
                    }
                    if (oppositeParam != null)
                    {
                        Vector3d xVecBase = new Vector3d(oppositeLine.PointAt(oppositeParam.Value) - oppositeLine.PointAt(0));
                        Vector3d xVecAdd = new Vector3d(direction);
                        xVecAdd.Unitize();
                        xVecAdd.Reverse();
                        xVecAdd = xVecAdd * addDist;
                        xVec = xVecBase + xVecAdd;
                        xForm = Transform.Translation(xVec);
                    }
                }

                double param = 0;
                Line longestLine = testLines[0];
                foreach (Line testLine in testLines)
                {
                    bool success = Intersection.LinePlane(testLine, plane, out double tempParam);
                    if (success && tempParam > param)
                    {
                        param = tempParam;
                        longestLine = testLine;
                    }
                }

                //results.Debug = longestLine.PointAt(param);

                extrudeVec = ((longestLine.PointAt(0).DistanceTo(longestLine.PointAt(param)) + addDist) * extrudeVec) - xVec;

                Brep baseExtrude = null;

                Curve baseCurve = null;
                Brep baseBrep = null;

                /**
                if (GH_Convert.ToCurve_Primary(toExtrude, ref rc))
                {
                    rc.Transform(xForm);
                    Surface val = Surface.CreateExtrusion(rc, extrudeVec);
                    if (val == null)
                    {
                        //AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve could not be extruded");
                    }
                    else
                    {
                        rc2 = val.ToBrep();
                        rc2.Faces.SplitKinkyFaces();
                        baseExtrude = rc2;
                    }
                }
                else
                {
                    rc2 = null;
                    if (GH_Convert.ToBrep_Primary(toExtrude, ref rc2))
                    {
                        rc2.Transform(xForm);
                        rc2 = ExtrudeBrep(rc2, extrudeVec);
                        if (rc2 == null)
                        {
                            //AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Brep could not be extruded.");
                        }
                        else
                        {
                            baseExtrude = rc2;
                        }
                    }
                    else
                    {
                        rc = null;
                        if (GH_Convert.ToCurve_Secondary(toExtrude, ref rc))
                        {
                            rc.Transform(xForm);
                            Surface val2 = Surface.CreateExtrusion(rc, extrudeVec);
                            if (val2 == null)
                            {
                                //AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"{toExtrude.TypeName} could not be extruded.");
                            }
                            else
                            {
                                rc2 = val2.ToBrep();
                                rc2.Faces.SplitKinkyFaces();
                                baseExtrude = rc2;
                            }
                        }
                        else
                        {
                            rc2 = null;
                            if (GH_Convert.ToBrep_Secondary(toExtrude, ref rc2))
                            {
                                rc2.Transform(xForm);
                                rc2 = ExtrudeBrep(rc2, extrudeVec);
                                if (rc2 == null)
                                {
                                    //AddRuntimeMessage(GH_RuntimeMessageLevel.Error, $"{destination.TypeName} could not be extruded.");
                                }
                                else
                                {
                                    baseExtrude = rc2;
                                }
                            }
                            else
                            {
                                //base.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Cannot extrude {destination.TypeName} geometry.");
                            }
                        }
                    }
                }
                **/

                if (exGeo.ObjectType == Rhino.DocObjects.ObjectType.Curve)
                {
                    baseCurve = exGeo as Curve;
                    baseCurve.Transform(xForm);
                    Surface val = Surface.CreateExtrusion(baseCurve, extrudeVec);
                    if (val != null)
                    {
                        baseBrep = val.ToBrep();
                        baseBrep.Faces.SplitKinkyFaces();
                        baseExtrude = baseBrep;
                    }
                }
                else if(exGeo.HasBrepForm)
                {
                    baseBrep = Brep.TryConvertBrep(exGeo);
                    baseBrep.Transform(xForm);
                    baseBrep = ExtrudeBrep(baseBrep, extrudeVec);
                    if (baseBrep != null)
                    {
                        baseExtrude = baseBrep;
                    }
                }

                //results.Debug = baseExtrude;

                var resultList = new List<Brep>();
                var oppositeResults = new List<Brep>();

                if (baseExtrude != null)
                {
                    double planeAngle = Vector3d.VectorAngle(direction, plane.Normal);
                    if (!(addDist == 0 && (planeAngle == 0 || planeAngle == Math.PI)))
                    {
                        //flip plane if it is facing wrong direction
                        if (planeAngle > Math.PI * 0.5)
                        {
                            plane.Flip();
                        }
                        //make capped result if input is solid
                        if (baseExtrude.IsSolid)
                        {
                            Brep[] trimmedResults = baseExtrude.Trim(plane, tolerance);
                            foreach (Brep trimmedResult in trimmedResults)
                            {
                                var cappedResult = trimmedResult.CapPlanarHoles(tolerance);
                                if (cappedResult != null) resultList.Add(cappedResult);
                                else resultList.Add(trimmedResult);
                            }
                        }
                        //otherwise make open result
                        else
                        {
                            Brep[] trimmedResults = baseExtrude.Trim(plane, tolerance);
                            resultList.AddRange(trimmedResults);
                        }
                    }
                    else resultList.Add(baseExtrude);
                }

                //if there is an opposite plane, execute second trim
                if (opposite != Plane.Unset)
                {
                    double planeAngle = Vector3d.VectorAngle(direction, opposite.Normal);
                    if (!(addDist == 0 && (planeAngle == 0 || planeAngle == Math.PI)))
                    {
                        //flip plane if it is facing wrong direction
                        if (planeAngle < Math.PI * 0.5)
                        {
                            opposite.Flip();
                        }

                        foreach (Brep firstTrim in resultList)
                        {
                            if (firstTrim != null)
                            {
                                //make capped result if input is solid
                                if (firstTrim.IsSolid)
                                {
                                    Brep[] trimmedResults = firstTrim.Trim(opposite, tolerance);
                                    foreach (Brep trimmedResult in trimmedResults)
                                    {
                                        var cappedResult = trimmedResult.CapPlanarHoles(tolerance);
                                        if (cappedResult != null) oppositeResults.Add(cappedResult);
                                        else oppositeResults.Add(trimmedResult);
                                    }
                                }
                                //otherwise make open result
                                else
                                {
                                    Brep[] trimmedResults = firstTrim.Trim(opposite, tolerance);
                                    oppositeResults.AddRange(trimmedResults);
                                }
                            }
                        }
                    }
                    else oppositeResults.AddRange(resultList);

                }

                if (opposite == Plane.Unset) results.Extrusion = resultList;
                else results.Extrusion = oppositeResults;
            }
            return results;
        }

        public static Brep ExtrudeBrep(Brep brp, Vector3d dir)
        {
            //IL_0017: Unknown result type (might be due to invalid IL or missing references)
            //IL_002b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0032: Unknown result type (might be due to invalid IL or missing references)
            //IL_0040: Unknown result type (might be due to invalid IL or missing references)
            //IL_0047: Unknown result type (might be due to invalid IL or missing references)
            //IL_004c: Unknown result type (might be due to invalid IL or missing references)
            //IL_0051: Expected O, but got Unknown
            //IL_009a: Unknown result type (might be due to invalid IL or missing references)
            //IL_009b: Unknown result type (might be due to invalid IL or missing references)
            //IL_00a0: Expected O, but got Unknown
            //IL_00a8: Unknown result type (might be due to invalid IL or missing references)
            //IL_00ad: Expected O, but got Unknown
            //IL_00b1: Unknown result type (might be due to invalid IL or missing references)
            //IL_00d1: Unknown result type (might be due to invalid IL or missing references)
            //IL_00d6: Expected O, but got Unknown
            //IL_00d8: Unknown result type (might be due to invalid IL or missing references)
            checked
            {
                if (!dir.IsZero)
                {
                    List<Curve> list = new List<Curve>();
                    int num = brp.Edges.Count - 1;
                    for (int i = 0; i <= num; i++)
                    {
                        if (brp.Edges[i].TrimCount == 1)
                        {
                            Curve item = brp.Edges[i].DuplicateCurve();
                            list.Add(item);
                        }
                    }
                    if (list.Count != 0)
                    {
                        List<Brep> list2 = new List<Brep>
                        {
                            brp
                        };
                        int num2 = list.Count - 1;
                        for (int j = 0; j <= num2; j++)
                        {
                            Surface val = Surface.CreateExtrusion(list[j], dir);
                            if (val != null)
                            {
                                Brep val2 = val.ToBrep();
                                val2.Faces.SplitKinkyFaces();
                                list2.Add(val2);
                            }
                        }
                        Brep val3 = brp.DuplicateBrep();
                        val3.Translate(dir);
                        list2.Add(val3);
                        Brep[] array = Brep.JoinBreps(unchecked((IEnumerable<Brep>)list2), DocumentTolerance());
                        if (array != null)
                        {
                            return array[0];
                        }
                        return brp;
                    }
                    return brp;
                }
                return brp;
            }
        }

        public static Brep ExtrudeBrep(Brep brp, Point3d tip)
        {
            //IL_0007: Unknown result type (might be due to invalid IL or missing references)
            //IL_001b: Unknown result type (might be due to invalid IL or missing references)
            //IL_0022: Unknown result type (might be due to invalid IL or missing references)
            //IL_0031: Unknown result type (might be due to invalid IL or missing references)
            //IL_0038: Unknown result type (might be due to invalid IL or missing references)
            //IL_003d: Unknown result type (might be due to invalid IL or missing references)
            //IL_0042: Expected O, but got Unknown
            //IL_0083: Unknown result type (might be due to invalid IL or missing references)
            //IL_0084: Unknown result type (might be due to invalid IL or missing references)
            //IL_0089: Expected O, but got Unknown
            //IL_0091: Unknown result type (might be due to invalid IL or missing references)
            //IL_0096: Expected O, but got Unknown
            //IL_009a: Unknown result type (might be due to invalid IL or missing references)
            List<Curve> list = new List<Curve>();
            checked
            {
                int num = brp.Edges.Count - 1;
                for (int i = 0; i <= num; i++)
                {
                    if (brp.Edges[i].TrimCount == 1)
                    {
                        list.Add(brp.Edges[i].DuplicateCurve());
                    }
                }
                if (list.Count != 0)
                {
                    List<Brep> list2 = new List<Brep>
                    {
                        brp
                    };
                    int num2 = list.Count - 1;
                    for (int j = 0; j <= num2; j++)
                    {
                        Surface val = Surface.CreateExtrusionToPoint(list[j], tip);
                        if (val != null)
                        {
                            Brep val2 = val.ToBrep();
                            val2.Faces.SplitKinkyFaces();
                            list2.Add(val2);
                        }
                    }
                    Brep[] array = Brep.JoinBreps(unchecked((IEnumerable<Brep>)list2), DocumentTolerance());
                    if (array != null)
                    {
                        return array[0];
                    }
                    return brp;
                }
                return brp;
            }
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            if (InPreSolve)
            {
                IGH_GeometricGoo toExtrude = null;
                //if(!DA.GetData(0, ref toExtrude)) return;

                Vector3d direction = Vector3d.Unset;
                //if(!DA.GetData(1, ref direction)) return;

                Plane plane = Plane.Unset;
                //if(!DA.GetData(2, ref plane)) return;

                Plane oppositePlane = Plane.Unset;
                //if(!DA.GetData(3, ref oppositePlane)) return;

                double tolerance = new double();
                //DA.GetData(4, ref tolerance);

                Task<SolveResults> task = null;
                if (DA.GetData(0, ref toExtrude) && DA.GetData(1, ref direction) && DA.GetData(2, ref plane) && DA.GetData(3, ref oppositePlane) && DA.GetData(4, ref tolerance))
                {
                    Curve exCurve = null;
                    Brep exBrep = null;
                    GeometryBase exGeo = null;

                    if (GH_Convert.ToCurve_Primary(toExtrude, ref exCurve)) exGeo = exCurve.Duplicate() as GeometryBase;
                    else if (GH_Convert.ToBrep_Primary(toExtrude, ref exBrep)) exGeo = exBrep.Duplicate() as GeometryBase;
                    else if (GH_Convert.ToCurve_Secondary(toExtrude, ref exCurve)) exGeo = exCurve.Duplicate() as GeometryBase;
                    else if (GH_Convert.ToBrep_Secondary(toExtrude, ref exBrep)) exGeo = exBrep.Duplicate() as GeometryBase;

                    task = Task.Run(() => ComputeExtrusion(exGeo, direction, plane, oppositePlane, tolerance), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                IGH_GeometricGoo toExtrude = null;
                if (!DA.GetData(0, ref toExtrude)) return;

                Vector3d direction = Vector3d.Unset;
                if (!DA.GetData(1, ref direction)) return;

                Plane plane = Plane.Unset;
                if (!DA.GetData(2, ref plane)) return;

                Plane oppositePlane = Plane.Unset;
                if (!DA.GetData(3, ref oppositePlane)) return;

                double tolerance = new double();
                if(!DA.GetData(4, ref tolerance)) return;

                Curve exCurve = null;
                Brep exBrep = null;
                GeometryBase exGeo = null;

                if (GH_Convert.ToCurve_Primary(toExtrude, ref exCurve)) exGeo = exCurve.Duplicate() as GeometryBase;
                else if (GH_Convert.ToBrep_Primary(toExtrude, ref exBrep)) exGeo = exBrep.Duplicate() as GeometryBase;
                else if (GH_Convert.ToCurve_Secondary(toExtrude, ref exCurve)) exGeo = exCurve.Duplicate() as GeometryBase;
                else if (GH_Convert.ToBrep_Secondary(toExtrude, ref exBrep)) exGeo = exBrep.Duplicate() as GeometryBase;

                result = ComputeExtrusion(exGeo, direction, plane, oppositePlane, tolerance);
            }

            if(result != null)
            {
                DA.SetDataList(0, result.Extrusion);
                //DA.SetData(1, result.Debug);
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
                return Properties.Resource.ExtrudeToPlane;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("1fdfc88b-285a-4e02-88a5-796da9d2ce0b"); }
        }
    }
}