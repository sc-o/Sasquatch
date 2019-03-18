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
    public class FastSolidUnionMulti : GH_TaskCapableComponent<FastSolidUnionMulti.SolveResults>
    {
        Dictionary<Brep, BoundingBox> bb_cache;
        public bool strictBounding;
        public bool trueIntersection;

        /// <summary>
        /// Initializes a new instance of the FastSolidUnion class.
        /// </summary>
        public FastSolidUnionMulti()
          : base("Fast Solid Union", "FastSUnion",
              "Multi-Threaded Boolean Union with bounding box check. Multi-treading benefits when multiple lists are input.",
              "Sasquatch", "Brep")
        {
            bb_cache = new Dictionary<Brep, BoundingBox>();
            strictBounding = true;
            trueIntersection = false;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("strictFastSolidUnion", strictBounding);
            writer.SetBoolean("trueIntFastSolidUnion", trueIntersection);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("strictFastSolidUnion", ref strictBounding);
            reader.TryGetBoolean("trueIntFastSolidUnion", ref trueIntersection);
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
            pManager.AddBrepParameter("Breps", "B", "Breps to union as list", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance of union. Defaults to document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Solid union result", GH_ParamAccess.list);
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
            public List<Brep> Union { get; set; }
        }

        private static SolveResults ComputeUnion(List<BrepBB> breps, double tolerance, bool strict)
        {
            SolveResults results = new SolveResults();

            var breps_reduced = new List<BrepBB>();
            var breps_excuded = new List<BrepBB>();
            foreach (BrepBB brep in breps)
            {
                bool keep = false;
                var brepChecks = new List<BrepBB>(breps);
                brepChecks.Remove(brep);
                foreach(BrepBB brepCheck in brepChecks)
                {
                    if ((!strict && !UtilityFunctions.Excludes(brep.BoundingBox, brepCheck.BoundingBox)) || (strict && UtilityFunctions.BrepBrep(brep.Brep, brep.BoundingBox, brepCheck.Brep, brepCheck.BoundingBox) != UtilityFunctions.Relation.Outside))
                    {
                        keep = true;
                        break;
                    }
                }
                if (keep)
                {
                    breps_reduced.Add(brep);
                }
                else
                {
                    breps_excuded.Add(brep);
                }
            }

            var breps_toUnion = new List<Brep>();
            foreach (BrepBB brep_reduced in breps_reduced)
            {
                breps_toUnion.Add(brep_reduced.Brep);
            }

            var breps_results = new List<Brep>();
            foreach(BrepBB brep_excuded in breps_excuded)
            {
                breps_results.Add(brep_excuded.Brep);
            }

            Brep[] unionResults;
            lock (breps_toUnion)
            {
                unionResults = Brep.CreateBooleanUnion(breps_toUnion, tolerance);
            }

            if (unionResults != null && unionResults.Length != 0)
            {
                breps_results.AddRange(unionResults);
            }

            results.Union = breps_results;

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
                var wrapped_breps = new List<GH_Brep>();

                double tol = 0.001;
                //DA.GetData(1, ref tol);

                Task<SolveResults> task = null;
                if (DA.GetDataList(0, wrapped_breps) && DA.GetData(1, ref tol))
                {
                    List<Brep> brepsTemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in wrapped_breps) brepsTemp.Add(wrapped_brep.Value);

                    bool strict = trueIntersection;
                    bool accurate = strictBounding;

                    List<BrepBB> breps = new List<BrepBB>();
                    {
                        foreach (Brep brep in brepsTemp)
                        {
                            if (bb_cache.ContainsKey(brep))
                            {
                                breps.Add(new BrepBB(brep, bb_cache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                breps.Add(new BrepBB(brep, box));
                                bb_cache.Add(brep, box);
                            }
                        }
                    }

                    task = Task.Run(() => ComputeUnion(breps, tol, strict), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                var wrapped_breps = new List<GH_Brep>();
                if (!DA.GetDataList(0, wrapped_breps)) return;

                double tol = 0.001;
                if(!DA.GetData(1, ref tol)) return;

                List<Brep> brepsTemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in wrapped_breps) brepsTemp.Add(wrapped_brep.Value);

                bool strict = trueIntersection;
                bool accurate = strictBounding;

                List<BrepBB> breps = new List<BrepBB>();
                {
                    foreach (Brep brep in brepsTemp)
                    {
                        if (bb_cache.ContainsKey(brep))
                        {
                            breps.Add(new BrepBB(brep, bb_cache[brep]));
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(accurate);
                            breps.Add(new BrepBB(brep, box));
                            bb_cache.Add(brep, box);
                        }
                    }
                }

                result = ComputeUnion(breps, tol, strict);
            }

            if (result != null)
            {
                DA.SetDataList(0, result.Union);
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

        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon
        {
            get
            {
                //You can add image files to your project resources and access them like this:
                // return Resources.IconForThisComponent;
                return Properties.Resource.FastSolidUnion;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("1b05f28a-6b14-488a-ab1d-6dfe292ed51b"); }
        }
    }
}