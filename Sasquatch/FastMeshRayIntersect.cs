using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FastMeshRayIntersect : GH_TaskCapableComponent<FastMeshRayIntersect.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public FastMeshRayIntersect()
          : base("Fast Mesh-Ray Intersect", "FastMeshRay",
              "Milti-threaded mesh-ray intersection with bounding box check",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddMeshParameter("Meshes", "M", "Meshes as list. Do not join disjointed meshes for fastest calculations", GH_ParamAccess.list);
            pManager.AddPointParameter("Ray Start", "P", "Start point of ray", GH_ParamAccess.item);
            pManager.AddVectorParameter("Ray Direction", "V", "Direction of ray", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Hit", "H", "Boolean indicating hit or miss", GH_ParamAccess.item);
            pManager.AddIntegerParameter("Collision Index", "I", "Index of mesh which the ray colides with", GH_ParamAccess.item);
            pManager.AddNumberParameter("Ray Parameter", "T", "Distance to nearest intersection. -1 on miss", GH_ParamAccess.item);
        }

        public class SolveResults
        {
            public bool Hit { get; set; }
            public int Index { get; set; }
            public double Parameter { get; set; }
        }

        /**
        private static SolveResults ComputeIntersection(List<Mesh> meshes, Ray3d ray)
        {
            SolveResults results = new SolveResults();
            PreRay myRay = new PreRay(ray);
            double t = -1;
            int meshIndex = -1;
            foreach(Mesh mesh in meshes)
            {
                BoundingBox box = mesh.GetBoundingBox(false);
                if(RayBoxIntersect(myRay, box) == true)
                {
                    double tTemp = Rhino.Geometry.Intersect.Intersection.MeshRay(mesh, ray);
                    if(tTemp >= 0)
                    {
                        if(tTemp < t || t == -1){
                            t = tTemp;
                            meshIndex = meshes.IndexOf(mesh);
                        }
                    }
                }
            }

            results.Parameter = t;
            if (t >= 0)
            {
                results.Hit = true;
            } else
            {
                results.Hit = false;
            }
            results.Index = meshIndex;

            return results;
        }
        **/

        private static SolveResults ComputeIntersection(List<Mesh> meshes, Ray3d ray)
        {
            SolveResults results = new SolveResults();
            double t = -1;
            int meshIndex = -1;
            foreach (Mesh mesh in meshes)
            {
                
                double tTemp = Rhino.Geometry.Intersect.Intersection.MeshRay(mesh, ray);
                if (tTemp >= 0)
                {
                    if (tTemp < t || t == -1)
                    {
                        t = tTemp;
                        meshIndex = meshes.IndexOf(mesh);
                    }
                }
                
            }

            results.Parameter = t;
            if (t >= 0)
            {
                results.Hit = true;
            }
            else
            {
                results.Hit = false;
            }
            results.Index = meshIndex;

            return results;
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            if (InPreSolve)
            {
                List<Mesh> meshes = new List<Mesh>();
                DA.GetDataList(0, meshes);

                Point3d rayStart = new Point3d();
                DA.GetData(1, ref rayStart);

                Vector3d rayDirection = new Vector3d();
                DA.GetData(2, ref rayDirection);

                Task<SolveResults> task = Task.Run(() => ComputeIntersection(meshes, new Ray3d(rayStart, rayDirection)), CancelToken);
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                List<Mesh> meshes = new List<Mesh>();
                DA.GetDataList(0, meshes);

                Point3d rayStart = new Point3d();
                DA.GetData(1, ref rayStart);

                Vector3d rayDirection = new Vector3d();
                DA.GetData(2, ref rayDirection);

                result = ComputeIntersection(meshes, new Ray3d(rayStart, rayDirection));
            }

            if (result != null)
            {
                DA.SetData(0, result.Hit);
                DA.SetData(1, result.Index);
                DA.SetData(2, result.Parameter);
            }
        }

        public class PreRay
        {
            public Ray3d Ray;
            public double XFrac;
            public double YFrac;
            public double ZFrac;
            public PreRay(Ray3d ray)
            {
                this.Ray = ray;
                this.XFrac = ray.Direction.X;
                this.YFrac = ray.Direction.Y;
                this.ZFrac = ray.Direction.Z;
            }
        }

        private static bool RayBoxIntersect(PreRay ray, BoundingBox box)
        {
            double t1 = (box.Corner(true, true, true).X - ray.Ray.Position.X) * ray.XFrac;
            double t2 = (box.Corner(false, false, false).X - ray.Ray.Position.X) * ray.XFrac;
            double t3 = (box.Corner(true, true, true).Y - ray.Ray.Position.X) * ray.YFrac;
            double t4 = (box.Corner(false, false, false).Y - ray.Ray.Position.X) * ray.YFrac;
            double t5 = (box.Corner(true, true, true).Z - ray.Ray.Position.X) * ray.ZFrac;
            double t6 = (box.Corner(false, false, false).Z - ray.Ray.Position.X) * ray.ZFrac;

            double tmin = Math.Max(Math.Max(Math.Min(t1, t2), Math.Min(t3, t4)), Math.Min(t5, t6));
            double tmax = Math.Min(Math.Min(Math.Max(t1, t2), Math.Max(t3, t4)), Math.Max(t5, t6));

            // if tmax < 0, ray (line) is intersecting AABB, but the whole AABB is behind us
            if (tmax < 0)
            {
                //t = tmax;
                return false;
            }

            // if tmin > tmax, ray doesn't intersect AABB
            else if (tmin > tmax)
            {
                //t = tmax;
                return false;
            }

            else
            {
                //t = tmin
                return true;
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
                return Properties.Resource.FastMeshIntersection;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("2d31f7c2-9c5d-4c09-a2b3-f86e975fc028"); }
        }
    }
}