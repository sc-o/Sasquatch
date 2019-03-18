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
    public class ClosestBrep : GH_TaskCapableComponent<ClosestBrep.SolveResults>
    {
        Dictionary<Brep, BoundingBox> bb_cache;
        private readonly bool computeNormal;
        public bool strictBounding;

        /// <summary>
        /// Initializes a new instance of the ClosestBrep class.
        /// </summary>
        public ClosestBrep()
          : base("Closest Brep", "ClosestB",
              "Find the closest Brep to a Point",
              "Sasquatch", "Brep")
        {
            bb_cache = new Dictionary<Brep, BoundingBox>();
            computeNormal = true;
            strictBounding = true;
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("strictClosestBrep", strictBounding);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("strictClosestBrep", ref strictBounding);
            return base.Read(reader);
        }

        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            ToolStripMenuItem boundingMenuItem = Menu_AppendItem(menu, "Accurate Bounding Boxes", Menu_BoundingClicked, true, strictBounding);
            boundingMenuItem.ToolTipText = "When checked computes accurate bounding boxes to narrow down closest brep results. Unchecking computes loose bounding boxes, which may be faster in some siuations.";
        }

        private void Menu_BoundingClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Accurate Bounding");
            strictBounding = !strictBounding;
            this.ExpireSolution(true);
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Breps", "B", "Breps as list", GH_ParamAccess.list);
            pManager.AddPointParameter("Point", "P", "Point to search from", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Brep Index", "I", "Index of closest Brep", GH_ParamAccess.item);
            pManager.AddPointParameter("Closest Point", "P", "Closest point on Brep", GH_ParamAccess.item);
            pManager.AddVectorParameter("Closest Normal", "N", "Closest normal on Brep", GH_ParamAccess.item);
        }

        public class SolveResults
        {
            public int? Index { get; set; }
            public Point3d? Point { get; set; }
            public Vector3d? Normal { get; set; }
        }

        private static SolveResults ComputeClosest(List<Brep> breps, List<BoundingBox> boxes, Point3d point, bool computeNormal)
        {
            SolveResults result = new SolveResults
            {
                Index = null
            };

            if (breps.Count == boxes.Count)
            {
                //create tuple of properties
                Tuple<Brep, BoundingBox, int>[] brepProps = new Tuple<Brep, BoundingBox, int>[breps.Count];
                for (int i = 0; i < brepProps.Length; i++)
                {
                    brepProps[i] = new Tuple<Brep, BoundingBox, int>(breps[i], boxes[i], i);
                }

                //array of distances to sort tuple with later
                double[] distances = new double[breps.Count];

                //unique indeces to perform final brep closest point calculation on
                HashSet<int> testIndeces = new HashSet<int>();

                //find min distance to all bounding boxes
                for (int i = 0; i < brepProps.Length; i++)
                {
                    distances[i] = brepProps[i].Item2.ClosestPoint(point).DistanceToSquared(point);

                    //add to test set if point is in bounding box
                    if (brepProps[i].Item2.Contains(point))
                    {
                        testIndeces.Add(brepProps[i].Item3);
                    }
                }

                //get closest bounding box and add to test set
                Array.Sort(distances, brepProps);
                testIndeces.Add(brepProps[0].Item3);

                //furthest point on closest bounding box will be used to see if there are other closest brep candidates
                double furthest = brepProps[0].Item2.FurthestPoint(point).DistanceToSquared(point);

                //add bounding boxes to test set if their closest point is closer than the closest bounding box's furthest point
                for (int i = 1; i < brepProps.Length; i++)
                {
                    if (distances[i] < furthest)
                    {
                        testIndeces.Add(brepProps[i].Item3);
                    }
                    else
                    {
                        break;
                    }
                }

                //perform full closest distance check on all breps in test set and return closest brep
                Brep closestBrep = null;
                double closestDist = -1;
                Point3d? closestPoint = null;
                Vector3d? normal = null;

                foreach (int testIndex in testIndeces)
                {
                    if (computeNormal)
                    {
                        bool found;
                        Point3d tempClosestPoint;
                        ComponentIndex ci;
                        double s;
                        double t;
                        Vector3d tempNormal;
                        lock (breps[testIndex])
                        {
                            found = breps[testIndex].ClosestPoint(point, out tempClosestPoint, out ci, out s, out t, 0, out tempNormal);
                        }
                        if (found)
                        {
                            double tempDist = tempClosestPoint.DistanceToSquared(point);
                            if (closestDist == -1)
                            {
                                closestDist = tempDist;
                                closestBrep = breps[testIndex];
                                closestPoint = tempClosestPoint;
                                normal = tempNormal;
                            }
                            else if (tempDist < closestDist)
                            {
                                closestDist = tempDist;
                                closestBrep = breps[testIndex];
                                closestPoint = tempClosestPoint;
                                normal = tempNormal;
                            }
                        }
                    }

                    else
                    {
                        Point3d tempClosestPoint;
                        lock (breps[testIndex])
                        {
                            tempClosestPoint = breps[testIndex].ClosestPoint(point);
                        }
                        if (tempClosestPoint != Point3d.Unset)
                        {
                            double tempDist = tempClosestPoint.DistanceToSquared(point);
                            if (closestDist == -1)
                            {
                                closestDist = tempDist;
                                closestBrep = breps[testIndex];
                                closestPoint = tempClosestPoint;
                            }
                            else if (tempDist < closestDist)
                            {
                                closestDist = tempDist;
                                closestBrep = breps[testIndex];
                                closestPoint = tempClosestPoint;
                            }
                        }
                    }
                }

                if (closestBrep != null)
                {
                    result.Index = breps.IndexOf(closestBrep);
                }

                result.Point = closestPoint;
                result.Normal = normal;
                
            }

            return result;

        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            if (InPreSolve)
            {
                List<Brep> breps = new List<Brep>();
                List<Brep> brepCopies = new List<Brep>();

                var wrapped_breps = new List<GH_Brep>();
                //if(!DA.GetDataList(0, wrapped_breps)) return;

                Point3d point = new Point3d();
                //if(!DA.GetData(1, ref point)) return;

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, wrapped_breps) && DA.GetData(1, ref point))
                {
                    foreach (GH_Brep wrapped_brep in wrapped_breps) breps.Add(wrapped_brep.Value);

                    List<BoundingBox> boxes = new List<BoundingBox>();

                    foreach (Brep brep in breps)
                    {
                        if (bb_cache.ContainsKey(brep))
                        {
                            boxes.Add(bb_cache[brep]);
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(strictBounding);
                            boxes.Add(box);
                            bb_cache.Add(brep, box);
                        }
                    }

                    task = Task.Run(() => ComputeClosest(breps, boxes, point, computeNormal), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                List<Brep> breps = new List<Brep>();
                List<Brep> brepCopies = new List<Brep>();

                var wrapped_breps = new List<GH_Brep>();
                if (!DA.GetDataList(0, wrapped_breps)) return;

                Point3d point = new Point3d();
                if (!DA.GetData(1, ref point)) return;

                foreach (GH_Brep wrapped_brep in wrapped_breps) breps.Add(wrapped_brep.Value);

                List<BoundingBox> boxes = new List<BoundingBox>();

                foreach (Brep brep in breps)
                {
                    if (bb_cache.ContainsKey(brep))
                    {
                        boxes.Add(bb_cache[brep]);
                    }
                    else
                    {
                        BoundingBox box = brep.GetBoundingBox(strictBounding);
                        boxes.Add(box);
                        bb_cache.Add(brep, box);
                    }
                }

                result = ComputeClosest(breps, boxes, point, computeNormal);
            }

            if(result != null)
            {
                DA.SetData(0, result.Index);
                DA.SetData(1, result.Point);
                if(computeNormal) DA.SetData(2, result.Normal);
            }
        }

        protected override void AfterSolveInstance()
        {
            base.AfterSolveInstance();
            bb_cache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void BeforeSolveInstance()
        {
            base.BeforeSolveInstance();
            bb_cache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void ValuesChanged()
        {
            base.ValuesChanged();
            bb_cache = new Dictionary<Brep, BoundingBox>();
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
                return Properties.Resource.ClosestBrep;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("39976a04-5734-44a5-a0f4-6a106a6bdaa2"); }
        }
    }
}