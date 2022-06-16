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
    public class TrimInsideOutsideMulti : GH_TaskCapableComponent<TrimInsideOutsideMulti.SolveResults>
    {
        Dictionary<Brep, BoundingBox> bb_cache;
        public bool computeBB;
        public bool strictBounding;
        public bool trueIntersection;
        public bool retainBB;

        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public TrimInsideOutsideMulti()
          : base("Trim Inside/Outside", "TrInOut",
              "Trim a brep with another brep. Trims either inside or outside the cutting brep can be kept.",
              "Sasquatch", "Brep")
        {
            bb_cache = new Dictionary<Brep, BoundingBox>();
            computeBB = true;
            strictBounding = true;
            trueIntersection = false;
            retainBB = true;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("computeBBTrimInsideOutside", computeBB);
            writer.SetBoolean("strictTrimInsideOutside", strictBounding);
            writer.SetBoolean("trueIntTrimInsideOutside", trueIntersection);
            writer.SetBoolean("retainTrimInsideOutside", retainBB);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("computeBBTrimInsideOutside", ref computeBB);
            reader.TryGetBoolean("strictTrimInsideOutside", ref strictBounding);
            reader.TryGetBoolean("trueIntTrimInsideOutside", ref trueIntersection);
            reader.TryGetBoolean("retainTrimInsideOutside", ref retainBB);
            return base.Read(reader);
        }

        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            ToolStripMenuItem computeBBMenuItem = Menu_AppendItem(menu, "Compute Bounding Boxes", Menu_ComputeClicked, true, computeBB);
            ToolStripMenuItem boundingMenuItem = Menu_AppendItem(menu, "Accurate Bounding Boxes", Menu_BoundingClicked, true, strictBounding);
            ToolStripMenuItem strictIntMenuItem = Menu_AppendItem(menu, "Strict Intersection Check", Menu_IntersectionClicked, true, trueIntersection);
            ToolStripMenuItem retainMenuItem = Menu_AppendItem(menu, "Recompute Bounds of Cut Objects", Menu_RetainBBClicked, true, !retainBB);
            computeBBMenuItem.ToolTipText = "When checked computes bonding boxes to see if they intersect before performing boolean. If the breps are known to intersect, uncheck this for faster calculations.";
            boundingMenuItem.ToolTipText = "When checked computes accurate bounding boxes to check if boolean difference computing should occur. Unchecking computes loose bounding boxes, which may be faster in some siuations.";
            strictIntMenuItem.ToolTipText = "When checked computes if objects truly intersect before computing boolean difference. May speed up calculations in certain cases.";
            retainMenuItem.ToolTipText = "When checked the bounding box is recomputed every time an object is cut by another object. May speed up calculations in certain cases.";
        }

        private void Menu_ComputeClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Compute Bounding");
            computeBB = !computeBB;
            this.ExpireSolution(true);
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

        private void Menu_RetainBBClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Retain Bounding");
            retainBB = !retainBB;
            this.ExpireSolution(true);
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Breps to Trim", "B", "Set of breps to trim.", GH_ParamAccess.item);
            pManager.AddBrepParameter("Cutting Breps", "C", "Set to breps to cut with.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Subtraction tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddBooleanParameter("Keep Inside/Outside", "S", "False to keep trims outside of the cutting brep, true to keep trims inside of the cutting brep. Default it false.", GH_ParamAccess.item, false);
            //pManager.AddBooleanParameter("Strict", "S", "True to check for true interesection, false to only check bounding boxes", GH_ParamAccess.item, false);
            //pManager.AddBooleanParameter("Accurate Bounding", "C", "true to compute accurate bounding boxes", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Trim result.", GH_ParamAccess.list);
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
            public List<Tuple<Brep, BoundingBox>> Subtracted { get; set; }
        }

        private static SolveResults ComputeDifference(Tuple<Brep, BoundingBox> subtractFrom, List<Tuple<Brep, BoundingBox>> subtractWith, double tolerance, bool strict, bool accurate, bool retainBB, bool useBB, bool flipCutters)
        {
            SolveResults results = new SolveResults
            {
                Subtracted = new List<Tuple<Brep, BoundingBox>>
                {
                    subtractFrom
                }
            };

            var dict = subtractFrom.Item1.UserDictionary;
            var userStrings = subtractFrom.Item1.GetUserStrings();

            if (subtractWith.Count > 0)
            {
                foreach (Tuple<Brep, BoundingBox> cutter in subtractWith)
                {
                    if (results.Subtracted.Count > 0)
                    {
                        List<Tuple<Brep, BoundingBox>> tempResults = new List<Tuple<Brep, BoundingBox>>(results.Subtracted);
                        foreach (Tuple<Brep, BoundingBox> result in results.Subtracted)
                        {
                            if (useBB && strict)
                            {
                                lock (cutter.Item1)
                                {
                                    if (flipCutters)
                                    {
                                        cutter.Item1.Flip();
                                    }
                                    UtilityFunctions.Relation relation = UtilityFunctions.BrepBrep(cutter.Item1, cutter.Item2, result.Item1, result.Item2);


                                    if (relation == UtilityFunctions.Relation.Inside)
                                    {
                                        tempResults.Remove(result);
                                    }
                                    else if (relation == UtilityFunctions.Relation.Intersecting)
                                    {
                                        tempResults.Remove(result);
                                        Brep[] tempResult = result.Item1.Trim(cutter.Item1, tolerance);

                                        if (tempResult != null)
                                        {
                                            foreach (Brep individualResult in tempResult)
                                            {
                                                if (retainBB) tempResults.Add(new Tuple<Brep, BoundingBox>(individualResult, subtractFrom.Item2));
                                                else tempResults.Add(new Tuple<Brep, BoundingBox>(individualResult, individualResult.GetBoundingBox(accurate)));
                                            }
                                        }
                                        else
                                        {
                                            tempResults.Add(result);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                if (!useBB || !UtilityFunctions.Excludes(result.Item2, cutter.Item2))
                                {
                                    lock (cutter.Item1)
                                    {
                                        if (flipCutters)
                                        {
                                            cutter.Item1.Flip();
                                        }
                                        tempResults.Remove(result);
                                        Brep[] tempResult = result.Item1.Trim(cutter.Item1, tolerance);
                                        if (tempResult != null)
                                        {
                                            if (tempResult.Length != 0)
                                            {
                                                foreach (Brep individualResult in tempResult)
                                                {
                                                    if (retainBB) tempResults.Add(new Tuple<Brep, BoundingBox>(individualResult, subtractFrom.Item2));
                                                    else tempResults.Add(new Tuple<Brep, BoundingBox>(individualResult, individualResult.GetBoundingBox(accurate)));
                                                }
                                            }
                                            else if (!cutter.Item1.IsPointInside(result.Item1.Edges[0].PointAtStart, tolerance, true))
                                            //else if(!UtilityFunctions.PointInBrep(cutter.Brep, result.Brep.Edges[0].PointAtStart, tolerance, 0.001, true))
                                            {
                                                tempResults.Add(result);
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        for (int i = 0; i < tempResults.Count; i++)
                        {
                            
                            if (tempResults[i].Item1 != null && tempResults[i].Item1.UserDictionary == null)
                            {
                                int tries = 0;
                                while (tempResults[i].Item1.UserDictionary == null && tries < 100)
                                {
                                    tempResults[i] = new Tuple<Brep, BoundingBox>(tempResults[i].Item1.DuplicateBrep(), tempResults[i].Item2);
                                    tries++;
                                }
                            }
                            if (dict != null && tempResults[i].Item1 != null && tempResults[i].Item1.UserDictionary != null)
                            {
                                tempResults[i].Item1.UserDictionary.AddContentsFrom(dict);
                            }

                            if (userStrings != null && userStrings.Count != 0)
                            {
                                var keys = userStrings.AllKeys;
                                foreach (var key in keys)
                                {
                                    tempResults[i].Item1.SetUserString(key, userStrings[key]);
                                }
                            }
                        }
                        results.Subtracted = new List<Tuple<Brep, BoundingBox>>(tempResults);
                        
                    }
                    
                }
            }
            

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
                Brep subtractFromTemp = new Brep();
                //if(!DA.GetData(0, ref subtractFromTemp)) return;

                var wrapped_breps = new List<GH_Brep>();
                //if(!DA.GetDataList(1, wrapped_breps)) return;
                
                double tol = 0.001;
                //DA.GetData(2, ref tol);

                bool flip = false;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref subtractFromTemp) && DA.GetDataList(1, wrapped_breps) && DA.GetData(2, ref tol) && DA.GetData(3, ref flip))
                {
                    List<Brep> subtractWithTemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in wrapped_breps) subtractWithTemp.Add(wrapped_brep.Value);

                    bool strict = trueIntersection;
                    bool accurate = strictBounding;

                    //BrepBB subtractFrom = new BrepBB(subtractFromTemp, accurate);
                    var subtractFrom = new Tuple<Brep, BoundingBox>(subtractFromTemp, subtractFromTemp.GetBoundingBox(accurate));

                    //List<BrepBB> subtractWith = new List<BrepBB>();
                    var subtractWith = new List<Tuple<Brep, BoundingBox>>();
                    {
                        foreach (Brep brep in subtractWithTemp)
                        {
                            if (computeBB)
                            {
                                if (bb_cache.ContainsKey(brep))
                                {
                                    //subtractWith.Add(new BrepBB(brep, bb_cache[brep]));
                                    subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), bb_cache[brep]));
                                }
                                else
                                {
                                    BoundingBox box = brep.GetBoundingBox(accurate);
                                    //subtractWith.Add(new BrepBB(brep, box));
                                    subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), box));
                                    bb_cache.Add(brep, box);
                                }
                            }
                            else
                            {
                                //subtractWith.Add(new BrepBB(brep, BoundingBox.Unset));
                                subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), BoundingBox.Unset));
                            }
                        }
                    }

                    //Queue up the task
                    task = Task.Run(() => ComputeDifference(subtractFrom, subtractWith, tol, strict, accurate, retainBB, computeBB, flip), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                //Compute right here; collect input data
                Brep subtractFromTemp = new Brep();
                if (!DA.GetData(0, ref subtractFromTemp)) return;
                
                var wrapped_breps = new List<GH_Brep>();
                if (!DA.GetDataList(1, wrapped_breps)) return;

                double tol = DocumentTolerance();
                if(!DA.GetData(2, ref tol)) return;

                bool flip = false;
                if (!DA.GetData(3, ref flip)) return;

                List<Brep> subtractWithTemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in wrapped_breps) subtractWithTemp.Add(wrapped_brep.Value);

                bool strict = trueIntersection;
                bool accurate = strictBounding;

                //BrepBB subtractFrom = new BrepBB(subtractFromTemp, accurate);
                var subtractFrom = new Tuple<Brep, BoundingBox>(subtractFromTemp, subtractFromTemp.GetBoundingBox(accurate));

                //List<BrepBB> subtractWith = new List<BrepBB>();
                var subtractWith = new List<Tuple<Brep, BoundingBox>>();
                {
                    foreach (Brep brep in subtractWithTemp)
                    {
                        if (computeBB)
                        {
                            if (bb_cache.ContainsKey(brep))
                            {
                                //subtractWith.Add(new BrepBB(brep, bb_cache[brep]));
                                subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), bb_cache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                //subtractWith.Add(new BrepBB(brep, box));
                                subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), box));
                                bb_cache.Add(brep, box);
                            }
                        }
                        else
                        {
                            //subtractWith.Add(new BrepBB(brep, BoundingBox.Unset));
                            subtractWith.Add(new Tuple<Brep, BoundingBox>(brep.DuplicateBrep(), BoundingBox.Unset));
                        }
                    }
                }

                //Compute results on given data
                result = ComputeDifference(subtractFrom, subtractWith, tol, strict, accurate, retainBB, computeBB, flip);
            }

            //Set output data
            if (result != null)
            {
                List<Brep> brepResults = new List<Brep>();
                foreach(Tuple<Brep, BoundingBox> brepResult in result.Subtracted)
                {
                    brepResults.Add(brepResult.Item1);
                }
                DA.SetDataList(0, brepResults);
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
                
                //if (!brep.IsPointInside(b2.Edges[0].PointAtStart, 1E-05, false))
                if(!UtilityFunctions.PointInBrep(brep, b2.Edges[0].PointAtStart, 1E-05, 0.001))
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
                return Properties.Resource.Trim_Inside_Outside;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("e1406e4a-7c8f-4881-bcc8-9f8652a3ecec"); }
        }
    }
}