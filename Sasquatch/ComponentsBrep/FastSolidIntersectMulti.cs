using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;
using System.Windows.Forms;
using GH_IO.Serialization;

namespace Sasquatch
{
    public class FastSolidIntersectMulti : GH_TaskCapableComponent<FastSolidIntersectMulti.SolveResults>
    {
        Dictionary<Brep, BoundingBox> bb_cache;
        public bool strictBounding;
        public bool trueIntersection;

        /// <summary>
        /// Initializes a new instance of the FastSolidIntersectMulti class.
        /// </summary>
        public FastSolidIntersectMulti()
          : base("Fast Solid Intersect", "FastSInt",
              "Multi-Threaded Boolean Intersection with bounding box check. Properly intersects sets of multiple Breps. Multi-threading benefits when grafted lists or multiple lists are input.",
              "Sasquatch", "Brep")
        {
            bb_cache = new Dictionary<Brep, BoundingBox>();
            strictBounding = true;
            trueIntersection = false;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("strictFastSolidInt", strictBounding);
            writer.SetBoolean("trueIntFastSolidInt", trueIntersection);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("strictFastSolidInt", ref strictBounding);
            reader.TryGetBoolean("trueIntFastSolidInt", ref trueIntersection);
            return base.Read(reader);
        }

        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            ToolStripMenuItem boundingMenuItem = Menu_AppendItem(menu, "Accurate Bounding Boxes", Menu_BoundingClicked, true, strictBounding);
            ToolStripMenuItem strictIntMenuItem = Menu_AppendItem(menu, "Strict Intersection Check", Menu_IntersectionClicked, true, trueIntersection);
            boundingMenuItem.ToolTipText = "When checked computes accurate bounding boxes to check if boolean intersection computing should occur. Unchecking computes loose bounding boxes, which may be faster in some siuations.";
            strictIntMenuItem.ToolTipText = "When checked computes if objects truly intersect before computing boolean intersection. May speed up calculations in certain cases.";
        }

        private void Menu_BoundingClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Accurate Bounding");
            strictBounding = !strictBounding;
            this.ExpireSolution(true);
        }

        private void Menu_IntersectionClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("True Intersection");
            trueIntersection = !trueIntersection;
            this.ExpireSolution(true);
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("First Brep Set", "A", "First set of breps as list.", GH_ParamAccess.list);
            pManager.AddBrepParameter("Second Brep Set", "B", "Second set of breps as list", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of solid intersecion. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Solid intersection result", GH_ParamAccess.list);
        }

        public class BrepBB
        {
            public Brep Brep;
            public BoundingBox BoundingBox;
            public BrepBB(Brep brep, bool accurate)
            {
                this.Brep = brep;
                this.BoundingBox = brep.GetBoundingBox(accurate);
            }

            public BrepBB(Brep brep, BoundingBox box)
            {
                this.Brep = brep;
                this.BoundingBox = box;
            }
        }

        public class SolveResults
        {
            public Brep[] Intersected { get; set; }
        }

        private static SolveResults ComputeIntersection(List<BrepBB> setA, List<BrepBB> setB, double tolerance, bool strict)
        {
            SolveResults results = new SolveResults();

            var setA_reduced = new List<BrepBB>();
            foreach(BrepBB setA_item in setA)
            {
                bool keep = false;
                foreach(BrepBB setB_item in setB)
                {
                    if ((!strict && !UtilityFunctions.Excludes(setA_item.BoundingBox, setB_item.BoundingBox)) || (strict && UtilityFunctions.BrepBrep(setA_item.Brep, setA_item.BoundingBox, setB_item.Brep, setB_item.BoundingBox) != UtilityFunctions.Relation.Outside))
                    {
                        keep = true;
                        break;
                    }
                }
                if (keep)
                {
                    setA_reduced.Add(setA_item);
                }
            }
            setA = setA_reduced;

            var setB_reduced = new List<BrepBB>();
            foreach (BrepBB setB_item in setB)
            {
                bool keep = false;
                foreach (BrepBB setA_item in setA)
                {
                    if ((!strict && !UtilityFunctions.Excludes(setA_item.BoundingBox, setB_item.BoundingBox)) || (strict && UtilityFunctions.BrepBrep(setA_item.Brep, setA_item.BoundingBox, setB_item.Brep, setB_item.BoundingBox) != UtilityFunctions.Relation.Outside))
                    {
                        keep = true;
                        break;
                    }
                }
                if (keep)
                {
                    setB_reduced.Add(setB_item);
                }
            }
            setB = setB_reduced;

            var setA_brep = new List<Brep>();
            foreach(BrepBB setA_item in setA)
            {
                setA_brep.Add(setA_item.Brep);
            }

            var setB_brep = new List<Brep>();
            foreach (BrepBB setB_item in setB)
            {
                setB_brep.Add(setB_item.Brep);
            }

            results.Intersected = Brep.CreateBooleanIntersection(setA_brep, setB_brep, tolerance);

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
                //Fist Pass; collect input data
                var setA_wrapped = new List<GH_Brep>();

                var setB_wrapped = new List<GH_Brep>();

                double tol = 0.001;

                Task<SolveResults> task = null;

                if (DA.GetDataList(0, setA_wrapped) && DA.GetDataList(1, setB_wrapped) && DA.GetData(2, ref tol))
                {
                    List<Brep> setATemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in setA_wrapped) setATemp.Add(wrapped_brep.Value);

                    List<Brep> setBTemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                    bool strict = trueIntersection;
                    bool accurate = strictBounding;

                    List<BrepBB> setA = new List<BrepBB>();
                    {
                        foreach (Brep brep in setATemp)
                        {
                            if (bb_cache.ContainsKey(brep))
                            {
                                setA.Add(new BrepBB(brep.DuplicateBrep(), bb_cache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                setA.Add(new BrepBB(brep.DuplicateBrep(), box));
                                bb_cache.Add(brep, box);
                            }
                        }
                    }

                    List<BrepBB> setB = new List<BrepBB>();
                    {
                        foreach (Brep brep in setBTemp)
                        {
                            if (bb_cache.ContainsKey(brep))
                            {
                                setB.Add(new BrepBB(brep.DuplicateBrep(), bb_cache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                setB.Add(new BrepBB(brep.DuplicateBrep(), box));
                                bb_cache.Add(brep, box);
                            }
                        }
                    }

                    //Queue up the task
                    task = Task.Run(() => ComputeIntersection(setA, setB, tol, strict), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                //Compute right here; collect input data
                var setA_wrapped = new List<GH_Brep>();
                if (!DA.GetDataList(0, setA_wrapped)) return;

                var setB_wrapped = new List<GH_Brep>();
                if (!DA.GetDataList(1, setB_wrapped)) return;

                double tol = DocumentTolerance();
                if (!DA.GetData(2, ref tol)) return;

                List<Brep> setATemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in setA_wrapped) setATemp.Add(wrapped_brep.Value);

                List<Brep> setBTemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                bool strict = trueIntersection;
                bool accurate = strictBounding;

                List<BrepBB> setA = new List<BrepBB>();
                {
                    foreach (Brep brep in setATemp)
                    {
                        if (bb_cache.ContainsKey(brep))
                        {
                            setA.Add(new BrepBB(brep.DuplicateBrep(), bb_cache[brep]));
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(accurate);
                            setA.Add(new BrepBB(brep.DuplicateBrep(), box));
                            bb_cache.Add(brep, box);
                        }
                    }
                }

                List<BrepBB> setB = new List<BrepBB>();
                {
                    foreach (Brep brep in setBTemp)
                    {
                        if (bb_cache.ContainsKey(brep))
                        {
                            setB.Add(new BrepBB(brep.DuplicateBrep(), bb_cache[brep]));
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(accurate);
                            setB.Add(new BrepBB(brep.DuplicateBrep(), box));
                            bb_cache.Add(brep, box);
                        }
                    }
                }

                //Compute results on given data
                result = ComputeIntersection(setA, setB, tol, strict);
            }

            //Set output data
            if (result != null)
            {
                DA.SetDataList(0, result.Intersected);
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

        /**
        private enum Relation
        {
            None = -1,
            Inside,
            Intersecting,
            Outside
        }

        private static Relation BrepBrep(Brep brep, BoundingBox bbox, Brep b2, BoundingBox bbox2)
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
                {
                    return Relation.Outside;
                }
                return Relation.Inside;
            }
            return Relation.Outside;
        }

        private static bool Excludes(BoundingBox b0, BoundingBox b1)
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
        **/

        /**
        public class SolveResults
        {
            public Brep[] Intersection { get; set; }
        }

        private static SolveResults ComputeIntersection(List<Brep> setA, List<Brep> setB, double tolerance)
        {
            SolveResults results = new SolveResults();

            Brep[] intersectionResults = Brep.CreateBooleanIntersection(setA, setB, tolerance);
            
            results.Intersection = intersectionResults;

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
                List<Brep> setA = new List<Brep>();
                //if(!DA.GetDataList(0, setA)) return;

                List<Brep> setB = new List<Brep>();
                //if(!DA.GetDataList(1, setB)) return;

                double tol = 0.001;
                //DA.GetData(2, ref tol);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, setA) && DA.GetDataList(1, setB) && DA.GetData(2, ref tol))
                {
                    task = Task.Run(() => ComputeIntersection(setA, setB, tol), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                List<Brep> setA = new List<Brep>();
                if (!DA.GetDataList(0, setA)) return;

                List<Brep> setB = new List<Brep>();
                if (!DA.GetDataList(1, setB)) return;

                double tol = 0.001;
                if(!DA.GetData(2, ref tol)) return;

                result = ComputeIntersection(setA, setB, tol);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Intersection);
            }
        }
        **/

        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon
        {
            get
            {
                //You can add image files to your project resources and access them like this:
                // return Resources.IconForThisComponent;
                return Properties.Resource.FastSolidIntersect;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("91a98ae6-97c9-4755-a62f-eddd823fa3b2"); }
        }
    }
}