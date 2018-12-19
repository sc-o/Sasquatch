using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SortPtPolar : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public SortPtPolar()
          : base("Sort Points Polar", "SortPtPolar",
              "Sort points by polar angle relative to a plane.",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddPointParameter("Points", "P", "Points as list to sort", GH_ParamAccess.list);
            pManager.AddPlaneParameter("Refernce Plane", "R", "Plane to define polar coordinate system", GH_ParamAccess.item, Plane.WorldXY);
            pManager.AddGenericParameter("Values", "V", "Optional list of values to sort alongside points", GH_ParamAccess.list);
            pManager[2].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddPointParameter("Sorted Points", "P", "Sorted Points", GH_ParamAccess.list);
            pManager.AddGenericParameter("Sorted Values", "V", "Sorted Values", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<Point3d> points = new List<Point3d>();
            if(!DA.GetDataList(0, points)) return;

            Plane plane = new Plane();
            if(!DA.GetData(1, ref plane)) return;

            List<Object> values = new List<Object>();
            DA.GetDataList(2, values);

            List<double> polarAngles = new List<double>();
            foreach (Point3d point in points) {
                plane.ClosestParameter(point, out double u, out double v);
                polarAngles.Add(Math.Atan2(v, u));
            }

            Point3d[] pointArray = points.ToArray();
            double[] angleArray = polarAngles.ToArray();
            Array.Sort(angleArray, pointArray);
            DA.SetDataList(0, pointArray);

            if(values != null && values.Count == points.Count)
            {
                Object[] valueArray = values.ToArray();
                angleArray = polarAngles.ToArray();
                Array.Sort(angleArray, valueArray);
                DA.SetDataList(1, valueArray);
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
                return Properties.Resource.SortPolar;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("9f0251f0-a660-4383-9a59-d90630aaf8cf"); }
        }
    }
}