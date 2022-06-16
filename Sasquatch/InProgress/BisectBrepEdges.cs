using System;
using System.Collections;
using System.Collections.Generic;

using Rhino;
using Rhino.Geometry;

using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace Sasquatch
{
    public static class BrepFaceExtentions
    {
        public static Point3d EdgeAverage(this BrepFace f, Brep parentBrep)
        {
            double avgX = 0;
            double avgY = 0;
            double avgZ = 0;

            foreach (int i in f.AdjacentEdges())
            {
                double t;
                parentBrep.Edges[i].NormalizedLengthParameter(0.5, out t);
                Point3d tempPt = parentBrep.Edges[i].PointAt(t);
                avgX += tempPt.X / f.AdjacentEdges().Length;
                avgY += tempPt.Y / f.AdjacentEdges().Length;
                avgZ += tempPt.Z / f.AdjacentEdges().Length;
            }

            return new Point3d(avgX, avgY, avgZ);
        }
    }

    public class BisectBrepEdges : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public BisectBrepEdges()
          : base("Bisect Brep Edges", "BiEdge",
              "Bisects all edges of a brep with a plane",
              "Sasquatch", "Brep")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {

            pManager.AddBrepParameter("Brep", "B", "Brep", GH_ParamAccess.tree);

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {

            pManager.AddPlaneParameter("Edge Planes", "EdgePl", "Edge Planes", GH_ParamAccess.tree);
            pManager.AddPlaneParameter("Face Planes", "FacePl", "Face Planes", GH_ParamAccess.tree);
            pManager.AddBrepParameter("A", "A", "A", GH_ParamAccess.tree);

        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {

            var B = new GH_Structure<GH_Brep>();
            if (!DA.GetDataTree(0, out B)) return;

            GH_Structure<GH_Plane> planeTree = new GH_Structure<GH_Plane>();
            GH_Structure<GH_Plane> facePlaneTree = new GH_Structure<GH_Plane>();
            //GH_Path path = new GH_Path(0);
            //B.Graft(GH_GraftMode.GraftAll);
            B.Graft(GH_GraftMode.GraftAll);

            List<Brep> testBreps = new List<Brep>();

            var pathIndex = 0;
            foreach (GH_Path path in B.Paths)
            {
                var b = B.Branches[pathIndex][0].Value.DuplicateBrep();
                pathIndex++;
                //Brep b = B.Branches;
                GH_Path myPath = new GH_Path(path);

                foreach (BrepFace bF in b.Faces)
                {
                    List<GH_Plane> planes = new List<GH_Plane>();
                    List<GH_Plane> facePlanes = new List<GH_Plane>();

                    bF.SetDomain(0, new Interval(0, 1));
                    bF.SetDomain(1, new Interval(0, 1));

                    //Point3d centroid = AreaMassProperties.Compute(bF.ToBrep()).Centroid;
                    //double u;
                    //double v;
                    //bF.ClosestPoint(centroid, out u, out v);

                    foreach (int edgeI in bF.AdjacentEdges())
                    {
                        BrepEdge edge = b.Edges[edgeI];
                        double t;
                        edge.NormalizedLengthParameter(0.5, out t);

                        int[] faceIs = edge.AdjacentFaces();

                        if (faceIs.Length == 1)
                        {

                            Plane p = new Plane(edge.PointAt(t), edge.TangentAt(t), new Vector3d(Point3d.Subtract(edge.PointAt(t), bF.PointAt(0.5, 0.5))));
                            p.Rotate(Math.PI / 2, p.XAxis);
                            planes.Add(new GH_Plane(p));
                        }

                        if (faceIs.Length == 2)
                        {
                            BrepFace face0;
                            BrepFace face1;

                            if (bF == b.Faces[faceIs[0]])
                            {
                                face0 = b.Faces[faceIs[0]];
                                face1 = b.Faces[faceIs[1]];
                            }
                            else
                            {
                                face1 = b.Faces[faceIs[0]];
                                face0 = b.Faces[faceIs[1]];
                            }
                            face0.SetDomain(0, new Interval(0, 1));
                            face0.SetDomain(1, new Interval(0, 1));
                            face1.SetDomain(0, new Interval(0, 1));
                            face1.SetDomain(1, new Interval(0, 1));

                            double u0;
                            double v0;
                            face0.ClosestPoint(face0.EdgeAverage(b), out u0, out v0);
                            Point3d face0cent = face0.PointAt(u0, v0);

                            double u1;
                            double v1;
                            face1.ClosestPoint(face1.EdgeAverage(b), out u1, out v1);
                            Point3d face1cent = face1.PointAt(u1, v1);

                            Plane p = new Plane(edge.PointAt(t), edge.TangentAt(t), new Vector3d(Point3d.Subtract(edge.PointAt(t), face0cent)));
                            Plane refP = new Plane(p);
                            refP.Rotate(Math.PI / 2, p.YAxis);
                            p.Rotate(Vector3d.VectorAngle(new Vector3d(Point3d.Subtract(edge.PointAt(t), refP.ClosestPoint(face0cent))), new Vector3d(Point3d.Subtract(edge.PointAt(t), refP.ClosestPoint(face1cent))), refP) / 2, refP.ZAxis);
                            planes.Add(new GH_Plane(p));
                        }
                    }

                    double u;
                    double v;
                    bF.ClosestPoint(bF.EdgeAverage(b), out u, out v);
                    Console.WriteLine(u.ToString() + ", " + v.ToString());

                    testBreps.Add(bF.ToBrep());

                    Plane frame = new Plane();
                    bF.FrameAt(u, v, out frame);
                    facePlanes.Add(new GH_Plane(frame));


                    planeTree.AppendRange(planes, myPath);
                    facePlaneTree.AppendRange(facePlanes, myPath);
                    myPath = myPath.Increment(myPath.Length - 1);
                }
            }


            DA.SetDataTree(0, planeTree);
            DA.SetDataTree(1, facePlaneTree);

            GH_Structure<GH_Brep> testBrep = new GH_Structure<GH_Brep>();

            for(int i = 0; i < testBreps.Count; i++)
            {

                testBrep.Append(new GH_Brep(testBreps[i]));

            }

            DA.SetDataTree(2, testBrep);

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
                return Properties.Resource.Bisect_Brep_Edges;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("0e287177-21aa-424e-9799-fd5ae6905423"); }
        }

    }
}