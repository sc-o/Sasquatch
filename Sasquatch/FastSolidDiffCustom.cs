using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FastSolidDiffCustom : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the FastSolidDiffCustom class.
        /// </summary>
        public FastSolidDiffCustom()
          : base("Fast Solid Difference Custom", "FastSDiffCust",
              "Custom multi-threaded implementation of fast solid difference.",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Subtract From", "A", "Set to subtract from.", GH_ParamAccess.tree);
            pManager.AddBrepParameter("Subtract With", "B", "Set to subtract with.", GH_ParamAccess.tree);
            pManager.AddNumberParameter("Tolerance", "T", "Subtraction tolerance", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddIntegerParameter("Buckets per Core", "Bk", "The number of claculation buckets per logical processor on the local CPU. Fewer buckets may calculate faster but are more prone to bottlenecks. If set to 0 or lower, each object will be treated as an individual bucket", GH_ParamAccess.item, 4);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Subtraction result.", GH_ParamAccess.tree);
        }

        public class BrepBB
        {
            public GH_Brep Brep;
            public BoundingBox BoundingBox;
            public GH_Path Path;
            public int PathIndex;
            public BrepBB(GH_Brep brep, bool accurate, GH_Path path, int index)
            {
                this.Brep = brep;
                this.BoundingBox = brep.Value.GetBoundingBox(accurate);
                this.Path = path;
                this.PathIndex = index;
            }

            public BrepBB(GH_Brep brep, BoundingBox box, GH_Path path, int index)
            {
                this.Brep = brep;
                this.BoundingBox = box;
                this.Path = path;
                this.PathIndex = index;
            }
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var subtractFromTemp = new GH_Structure<GH_Brep>();
            if (!DA.GetDataTree(0, out subtractFromTemp)) return;

            var subtractWithTemp = new GH_Structure<GH_Brep>();
            if (!DA.GetDataTree(1, out subtractWithTemp)) return;

            var tol = 0.001;
            if (!DA.GetData(2, ref tol)) return;

            var bkPerCore = 4;
            if (!DA.GetData(3, ref bkPerCore)) return;

            int cores = Environment.ProcessorCount;

            
            int buckets = cores * bkPerCore;
            if (bkPerCore < 1) buckets = subtractFromTemp.DataCount;//one bucket per object if bucket per core are 0 or negative

            //create buckets of breps to subtract from
            var subFrom = new List<List<BrepBB>>();
            int bucketCapacity = subtractFromTemp.DataCount / buckets;
            int overflow = subtractFromTemp.DataCount % buckets;
            var capacityPerBucket = new List<int>();
            for (int i = 0; i < buckets; i++)
            {
                if (i < overflow)
                {
                    capacityPerBucket.Add(bucketCapacity + 1);
                }
                else
                {
                    capacityPerBucket.Add(bucketCapacity);
                }
            }
            int listIndex = 0;
            int itemIndex = 0;
            var subFromBk = new List<BrepBB>();
            foreach(var branch in subtractFromTemp.Branches)
            {
                int graftIndex = 0;
                foreach (var brep in branch)
                {
                    //if bucket size becomes greater than the capacity, then create a new bucket
                    if (subFrom.Count < buckets - 1 && subFromBk.Count >= capacityPerBucket[subFrom.Count])
                    {
                        subFrom.Add(subFromBk);
                        subFromBk = new List<BrepBB>();
                    }
                    //subFromBk.Add(new BrepBB(brep.Value.DuplicateBrep(), true, subtractFromTemp.get_Path(itemIndex).AppendElement(graftIndex), listIndex));
                    subFromBk.Add(new BrepBB(brep, true, new GH_Path(0), listIndex));
                    itemIndex++;
                    graftIndex++;
                }
                listIndex++;
            }
            subFrom.Add(subFromBk);


            //create buckets of breps to subtract with
            var subWith = new List<List<BrepBB>>();
            //convert tree to a single list of lists of BrepBBs
            foreach(var branch in subtractWithTemp.Branches)
            {
                var subWithBranch = new List<BrepBB>();
                foreach(var brep in branch)
                {
                    subWithBranch.Add(new BrepBB(brep, true, new GH_Path(-1), -1));
                }
                subWith.Add(subWithBranch);
            }

            //Compute results in parallel
            var results = new List<BrepBB>[subFrom.Count];
            
            Parallel.For(0, subFrom.Count, i =>
            {
                var tempResult = new List<BrepBB>();
                foreach(var brep in subFrom[i])
                {
                    var pathIndex = brep.PathIndex;
                    if(pathIndex >= subWith.Count)
                    {
                        pathIndex = subWith.Count - 1;
                    }
                    tempResult.AddRange(ComputeDifference(brep, subWith[pathIndex], tol, false, true, true, true));
                }
                results[i] = tempResult;
            });
            

            //Construct output tree
            var subtracted = new GH_Structure<GH_Brep>();
            foreach(var resultList in results)
            {
                foreach(var result in resultList)
                {
                    subtracted.Append(new GH_Brep(result.Brep), result.Path);
                }
            }

            DA.SetDataTree(0, subtracted);

        }

        private static List<BrepBB> ComputeDifference(BrepBB subtractFrom, List<BrepBB> subtractWith, double tolerance, bool strict, bool accurate, bool retainBB, bool useBB)
        {
            var results = new List<BrepBB>
            {
                subtractFrom
            };

            var dict = subtractFrom.Brep.Value.UserDictionary;
            var userStrings = subtractFrom.Brep.Value.GetUserStrings();

            if (subtractWith.Count > 0)
            {
                foreach (BrepBB cutter in subtractWith)
                {
                    if (results.Count > 0)
                    {
                        var tempResults = new List<BrepBB>(results);
                        foreach (BrepBB result in results)
                        {
                            if (useBB && strict)
                            {
                                UtilityFunctions.Relation relation;
                                lock (cutter)
                                {
                                    lock (result)
                                    {
                                        var cutterBrep = cutter.Brep.Value.DuplicateBrep();
                                        var resultBrep = result.Brep.Value.DuplicateBrep();
                                        
                                        relation = UtilityFunctions.BrepBrep(cutterBrep, cutter.BoundingBox, resultBrep, result.BoundingBox);

                                        cutterBrep.Dispose();
                                        resultBrep.Dispose();
                                    }
                                }

                                if (relation == UtilityFunctions.Relation.Inside)
                                {
                                    tempResults.Remove(result);
                                }
                                else if (relation == UtilityFunctions.Relation.Intersecting)
                                {
                                    tempResults.Remove(result);
                                    Brep[] tempResult;
                                    lock (result)
                                    {
                                        lock (cutter)
                                        {
                                            var cutterBrep = cutter.Brep.Value.DuplicateBrep();
                                            var resultBrep = result.Brep.Value.DuplicateBrep();
                                            
                                            tempResult = Brep.CreateBooleanDifference(resultBrep, cutterBrep, tolerance);

                                            cutterBrep.Dispose();
                                            resultBrep.Dispose();
                                        }
                                    }

                                    if (tempResult != null)
                                    {
                                        foreach (Brep individualResult in tempResult)
                                        {
                                            if (retainBB) tempResults.Add(new BrepBB(new GH_Brep(individualResult), subtractFrom.BoundingBox, subtractFrom.Path, subtractFrom.PathIndex));
                                            else tempResults.Add(new BrepBB(new GH_Brep(individualResult), accurate, subtractFrom.Path, subtractFrom.PathIndex));
                                        }
                                    }
                                    else
                                    {
                                        tempResults.Add(result);
                                    }
                                }
                                
                            }
                            else
                            {
                                if (!useBB || !UtilityFunctions.Excludes(result.BoundingBox, cutter.BoundingBox))
                                {
                                    
                                    tempResults.Remove(result);
                                    Brep[] tempResult;
                                    lock (result)
                                    {
                                        lock (cutter)
                                        {
                                            var cutterBrep = cutter.Brep.Value.DuplicateBrep();
                                            var resultBrep = result.Brep.Value.DuplicateBrep();
                                            
                                            tempResult = Brep.CreateBooleanDifference(resultBrep, cutterBrep, tolerance);

                                            if (tempResult != null)
                                            {
                                                if (tempResult.Length != 0)
                                                {
                                                    foreach (Brep individualResult in tempResult)
                                                    {
                                                        if (retainBB) tempResults.Add(new BrepBB(new GH_Brep(individualResult), subtractFrom.BoundingBox, subtractFrom.Path, subtractFrom.PathIndex));
                                                        else tempResults.Add(new BrepBB(new GH_Brep(individualResult), accurate, subtractFrom.Path, subtractFrom.PathIndex));
                                                    }
                                                }
                                                else if (!cutterBrep.IsPointInside(resultBrep.Edges[0].PointAtStart, tolerance, true))
                                                //else if(!UtilityFunctions.PointInBrep(cutter.Brep, result.Brep.Edges[0].PointAtStart, tolerance, 0.001, true))
                                                {
                                                    tempResults.Add(result);
                                                }
                                            }

                                            cutterBrep.Dispose();
                                            resultBrep.Dispose();
                                        }
                                    }
                                    
                                }
                            }
                        }

                        if (tempResults != null && tempResults.Count != 0)
                        {
                            foreach (var tempResult in tempResults)
                            {
                                if (tempResult.Brep != null && tempResult.Brep.Value.UserDictionary == null)
                                {
                                    int tries = 0;
                                    while (tempResult.Brep.Value.UserDictionary == null && tries < 100)
                                    {
                                        tempResult.Brep.Value = tempResult.Brep.Value.DuplicateBrep();
                                        tries++;
                                    }
                                }
                                if (dict != null && tempResult.Brep != null && tempResult.Brep.Value.UserDictionary != null)
                                {
                                    tempResult.Brep.Value.UserDictionary.AddContentsFrom(dict);
                                }

                                if (userStrings != null && userStrings.Count != 0)
                                {
                                    var keys = userStrings.AllKeys;
                                    foreach (var key in keys)
                                    {
                                        tempResult.Brep.Value.SetUserString(key, userStrings[key]);
                                    }
                                }
                            }
                        }
                        results = new List<BrepBB>(tempResults);
                    }

                }
            }


            return results;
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
                return Properties.Resource.Fast_Solid_Difference_Custom;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("aca1fc23-28c2-4d56-9fa4-2f9e70412524"); }
        }
    }
}