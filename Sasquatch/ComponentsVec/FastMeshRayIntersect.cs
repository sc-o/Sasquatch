using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using System.Windows.Forms;
using GH_IO.Serialization;

namespace Sasquatch
{
    public class FastMeshRayIntersect : GH_TaskCapableComponent<FastMeshRayIntersect.SolveResults>
    {
        Dictionary<Mesh, BoundingBox> bbCache;
        public bool accurate;
        public bool computeBB;
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public FastMeshRayIntersect()
          : base("Fast Mesh-Ray Intersect", "FastMeshRay",
              "Multi-threaded mesh-ray intersection with bounding box check",
              "Sasquatch", "Vector")
        {
            bbCache = new Dictionary<Mesh, BoundingBox>();
            accurate = true;
            computeBB = true;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("accurateMeshRay", accurate);
            writer.SetBoolean("computeBBMeshRay", computeBB);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("accurateMeshRay", ref accurate);
            reader.TryGetBoolean("computeBBMeshRay", ref computeBB);
            return base.Read(reader);
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddMeshParameter("Meshes", "M", "Meshes as list. Do not join disjointed meshes if computing bounding boxes for fastest calculations.", GH_ParamAccess.list);
            pManager.AddPointParameter("Ray Start", "P", "Start point of ray. Each list acts as a bucket calculated on a single thread.", GH_ParamAccess.list);
            pManager.AddVectorParameter("Ray Direction", "V", "Direction of ray. Each list acts as a bucket calculated on a single thread.", GH_ParamAccess.list);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Hit", "H", "Boolean indicating hit or miss", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Collision Index", "I", "Index of mesh which the ray colides with", GH_ParamAccess.list);
            pManager.AddNumberParameter("Ray Parameter", "T", "Distance to nearest intersection. -1 on miss", GH_ParamAccess.list);
        }

        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            ToolStripMenuItem boundingMenuItem = Menu_AppendItem(menu, "Accurate Bounding Boxes", Menu_BoundingClicked, true, accurate);
            ToolStripMenuItem computeBBMenuItem = Menu_AppendItem(menu, "Don't Compute Bounding Boxes", Menu_ComputeClicked, true, !computeBB);
            boundingMenuItem.ToolTipText = "When checked computes accurate bounding boxes to check if boolean difference computing should occur. Unchecking computes loose bounding boxes, which may be faster in some siuations.";
            computeBBMenuItem.ToolTipText = "When checked bounding boxes won't be computed. May be faster in some situations, like when the input mesh is a single large mesh rather than smaller disjointed meshes.";
        }

        private void Menu_BoundingClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Accurate Bounding");
            accurate = !accurate;
            this.ExpireSolution(true);
        }
        private void Menu_ComputeClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Compute Bounding");
            computeBB = !computeBB;
            this.ExpireSolution(true);
        }

        public class SolveResults
        {
            public List<bool> Hit { get; set; }
            public List<int> Index { get; set; }
            public List<double> Parameter { get; set; }
        }

        private static SolveResults ComputeIntersection(List<Mesh> meshes, List<Point3d> rayStart, List<Vector3d> rayDirection, List<BoundingBox> boxes, bool useBoundingBoxes)
        {
            SolveResults results = new SolveResults();
            if (rayStart.Count != rayDirection.Count) return results;
            if (useBoundingBoxes && meshes.Count != boxes.Count) return results;

            var rays = new List<PreRay>();
            var t = new List<double>();
            var meshIndex = new List<int>();
            for(int i = 0; i < rayStart.Count; i++)
            {
                rays.Add(new PreRay(new Ray3d(rayStart[i], rayDirection[i])));
                t.Add(-1);
                meshIndex.Add(-1);
            }

            var box = boxes[0];

            for (int i = 0; i < meshes.Count; i++)
            {
                var mesh = meshes[i];
                if(useBoundingBoxes) box = boxes[i];
                for (int j = 0; j < rays.Count; j++)
                {
                    if (!useBoundingBoxes || RayBoxIntersect(rays[j], box))
                    {
                        double tTemp;
                        lock (mesh) {
                            tTemp = Rhino.Geometry.Intersect.Intersection.MeshRay(mesh, rays[j].Ray);
                        }
                        if (tTemp >= 0)
                        {
                            if (tTemp < t[j] || t[j] == -1)
                            {
                                t[j] = tTemp;
                                meshIndex[j] = i;
                            }
                        }
                    }

                }
            }

            results.Parameter = t;

            List<bool> hits = new List<bool>();
            foreach (double parameter in t)
            {
                if (parameter >= 0)
                {
                    hits.Add(true);
                }
                else
                {
                    hits.Add(false);
                }
            }

            results.Hit = hits;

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
                var ghMeshes = new List<GH_Mesh>();
                //DA.GetDataList(0, ghMeshes);

                List<Point3d> rayStart = new List<Point3d>();
                //DA.GetDataList(1, rayStart);

                List<Vector3d> rayDirection = new List<Vector3d>();
                //DA.GetDataList(2, rayDirection);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, ghMeshes) && DA.GetDataList(1, rayStart) && DA.GetDataList(2, rayDirection))
                {
                    var meshes = new List<Mesh>();
                    var boxes = new List<BoundingBox>();

                    foreach (GH_Mesh ghMesh in ghMeshes)
                    {
                        var mesh = ghMesh.Value;
                        meshes.Add(mesh);

                        if (computeBB)
                        {
                            if (bbCache.ContainsKey(mesh))
                            {
                                boxes.Add(bbCache[mesh]);
                            }
                            else
                            {
                                var box = mesh.GetBoundingBox(accurate);
                                boxes.Add(box);
                                bbCache.Add(mesh, box);
                            }
                        }
                        else boxes.Add(new BoundingBox(0, 0, 0, 1, 1, 1));
                    }

                    if (rayStart.Count > rayDirection.Count)
                    {
                        for (int i = rayDirection.Count; i < rayStart.Count; i++)
                        {
                            rayDirection.Add(rayDirection[i - 1]);
                        }
                    }
                    else if (rayStart.Count < rayDirection.Count)
                    {
                        for (int i = rayStart.Count; i < rayDirection.Count; i++)
                        {
                            rayStart.Add(rayStart[i - 1]);
                        }
                    }

                    task = Task.Run(() => ComputeIntersection(meshes, rayStart, rayDirection, boxes, computeBB), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                var ghMeshes = new List<GH_Mesh>();
                if(!DA.GetDataList(0, ghMeshes)) return;

                var rayStart = new List<Point3d>();
                if(!DA.GetDataList(1, rayStart)) return;

                var rayDirection = new List<Vector3d>();
                if(!DA.GetDataList(2, rayDirection)) return;

                var meshes = new List<Mesh>();
                var boxes = new List<BoundingBox>();

                foreach (GH_Mesh ghMesh in ghMeshes)
                {
                    var mesh = ghMesh.Value;
                    meshes.Add(mesh);

                    if (computeBB)
                    {
                        if (bbCache.ContainsKey(mesh))
                        {
                            boxes.Add(bbCache[mesh]);
                        }
                        else
                        {
                            var box = mesh.GetBoundingBox(accurate);
                            boxes.Add(box);
                            bbCache.Add(mesh, box);
                        }
                    }
                    else boxes.Add(new BoundingBox(0, 0, 0, 1, 1, 1));
                }

                if (rayStart.Count > rayDirection.Count)
                {
                    for (int i = rayDirection.Count; i < rayStart.Count; i++)
                    {
                        rayDirection.Add(rayDirection[i - 1]);
                    }
                }
                else if (rayStart.Count < rayDirection.Count)
                {
                    for (int i = rayStart.Count; i < rayDirection.Count; i++)
                    {
                        rayStart.Add(rayStart[i - 1]);
                    }
                }

                result = ComputeIntersection(meshes, rayStart, rayDirection, boxes, computeBB);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Hit);
                DA.SetDataList(1, result.Index);
                DA.SetDataList(2, result.Parameter);
            }
        }

        protected override void AfterSolveInstance()
        {
            base.AfterSolveInstance();
            bbCache = new Dictionary<Mesh, BoundingBox>();
        }

        protected override void BeforeSolveInstance()
        {
            base.BeforeSolveInstance();
            bbCache = new Dictionary<Mesh, BoundingBox>();
        }

        protected override void ValuesChanged()
        {
            base.ValuesChanged();
            bbCache = new Dictionary<Mesh, BoundingBox>();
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
            double t3 = (box.Corner(true, true, true).Y - ray.Ray.Position.Y) * ray.YFrac;
            double t4 = (box.Corner(false, false, false).Y - ray.Ray.Position.Y) * ray.YFrac;
            double t5 = (box.Corner(true, true, true).Z - ray.Ray.Position.Z) * ray.ZFrac;
            double t6 = (box.Corner(false, false, false).Z - ray.Ray.Position.Z) * ray.ZFrac;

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