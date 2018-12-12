using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class BisectCurveCorners : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the BisectCornersWithPlanes class.
        /// </summary>
        public BisectCurveCorners()
          : base("Bisect Curve Corners", "Bisect",
              "Bisects all corners of a curve at its vertices",
              "Sasquatch", "Curve")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve", "C", "Curve to find corner bisections of", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPlaneParameter("Bisection Planes", "P", "Bisection planes.", GH_ParamAccess.list);
            pManager.AddVectorParameter("Bisection Vectors", "V", "Bisection vectors. The vector amplitude is equal to the sum of the ajacent tangent vectors.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve curve = null;
            if(!DA.GetData(0, ref curve)) return;

            var segments = curve.DuplicateSegments();
            var biPlanes = new List<Plane>();
            var biVecs = new List<Vector3d>();

            

            for (int i = 0; i < segments.Length - 1; i++)
            {
                var vec1 = segments[i].TangentAtEnd;
                var vec2 = segments[i + 1].TangentAtStart;

                vec1.Reverse();
                biVecs.Add(vec1 + vec2);
                vec1.Reverse();

                biPlanes.Add(new Plane(segments[i].PointAtEnd, vec1 + vec2));

                if (biVecs[i].Length != 0) {
                    biPlanes[i].Rotate(Vector3d.VectorAngle(biPlanes[i].XAxis, biVecs[i]), biPlanes[i].ZAxis);
                }
            }

            if (curve.IsClosed)
            {
                var vec1 = curve.TangentAtEnd;
                var vec2 = curve.TangentAtStart;

                biPlanes.Reverse();
                biVecs.Reverse();

                vec2.Reverse();
                biVecs.Add(vec1 + vec2);
                vec2.Reverse();

                biPlanes.Add(new Plane(curve.PointAtEnd, vec1 + vec2));

                biPlanes.Reverse();
                biVecs.Reverse();

                if (biVecs[0].Length != 0)
                {
                    biPlanes[0].Rotate(Vector3d.VectorAngle(biPlanes[0].XAxis, biVecs[0]), biPlanes[0].ZAxis);
                }
            }
            else
            {
                biPlanes.Reverse();
                biVecs.Reverse();

                biVecs.Add(new Vector3d(0,0,0));

                biPlanes.Add(new Plane(curve.PointAtStart, curve.TangentAtStart));

                biPlanes.Reverse();
                biVecs.Reverse();

                biVecs.Add(new Vector3d(0, 0, 0));

                biPlanes.Add(new Plane(curve.PointAtEnd, curve.TangentAtEnd));
            }

            DA.SetDataList(0, biPlanes);
            DA.SetDataList(1, biVecs);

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
                return Properties.Resource.BisectCurveCorners;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("6fa97750-5348-46fd-ae1e-ce41597c2148"); }
        }
    }
}