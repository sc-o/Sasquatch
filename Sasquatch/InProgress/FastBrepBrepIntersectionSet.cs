using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class FastBrepBrepIntersectionSet : GH_TaskCapableComponent<FastBrepBrepIntersectionSet.SolveResults>
    {

        Dictionary<Brep, BoundingBox> bbCache;

        /// <summary>
        /// Initializes a new instance of the FastBrepBrepIntersection class.
        /// </summary>
        public FastBrepBrepIntersectionSet()
          : base("Fast Brep Brep Intersection Set", "FastBBXSet",
              "Multithreaded intersection of two sets of breps with bounding box check to prevent excess calculations",
              "Sasquatch", "Brep")
        {
            bbCache = new Dictionary<Brep, BoundingBox>();
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("First Brep Set", "A", "First set of breps to intersect.", GH_ParamAccess.item);
            pManager.AddBrepParameter("Second Brep Set", "B", "Second set of breps to intersect.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for intersetion. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Intersection Curves", "C", "Intersection curves.", GH_ParamAccess.list);
            pManager.AddPointParameter("Intersection Points", "P", "Intersection points.", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Intersection Index", "I", "Index of items in set B that intersect with each item in set A", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public List<Curve> Curves { get; set; }
            public List<Point3d> Points { get; set; }
            public List<int> Indices { get; set; }
        }

        private static SolveResults ComputeIntersection(Tuple<Brep, BoundingBox> brep1, List<Tuple<Brep, BoundingBox>> breps2, double tolerance)
        {

            SolveResults results = new SolveResults();
            var intCurves = new List<Curve>();
            var intPoints = new List<Point3d>();
            var intIndices = new List<int>();

            int i = 0;
            foreach (var brep2 in breps2)
            {
                if (!UtilityFunctions.Excludes(brep1.Item2, brep2.Item2))
                {
                    lock (brep1.Item1)
                    {
                        lock (brep2.Item1)
                        {
                            Intersection.BrepBrep(brep1.Item1, brep2.Item1, tolerance, out Curve[] curves, out Point3d[] points);
                            
                            bool intersects = false;

                            if (curves != null && curves.Length > 0)
                            {
                                intCurves.AddRange(curves);
                                intersects = true;
                            }
                            if (points != null && points.Length > 0)
                            {
                                intPoints.AddRange(points);
                                intersects = true;
                            }

                            if(intersects) intIndices.Add(i);
                        }
                    }
                }
                i++;
            }
            

            results.Curves = intCurves;
            results.Points = intPoints;
            results.Indices = intIndices;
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
                var brepA_wrapped = new GH_Brep();

                var setB_wrapped = new List<GH_Brep>();

                double tol = 0.001;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref brepA_wrapped) && DA.GetDataList(1, setB_wrapped) && DA.GetData(2, ref tol))
                {
                    var accurate = true;

                    var brepATemp = brepA_wrapped.Value;

                    var setBTemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                    var bbA = new BoundingBox();
                        
                    if (bbCache.ContainsKey(brepATemp))
                    {
                        bbA = bbCache[brepATemp];
                    }
                    else
                    {
                        bbA = brepATemp.GetBoundingBox(accurate);
                        bbCache.Add(brepATemp, bbA);
                    }

                    var brepA = new Tuple<Brep, BoundingBox>(brepATemp, bbA);
                        
                    

                    var setB = new List<Tuple<Brep, BoundingBox>>();
                    {
                        foreach (Brep brep in setBTemp)
                        {
                            if (bbCache.ContainsKey(brep))
                            {
                                setB.Add(new Tuple<Brep, BoundingBox>(brep, bbCache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                setB.Add(new Tuple<Brep, BoundingBox>(brep, box));
                                bbCache.Add(brep, box);
                            }
                        }
                    }

                    //Queue up the task
                    task = Task.Run(() => ComputeIntersection(brepA, setB, tol), CancelToken);
                }
                TaskList.Add(task);
                return;

            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                var brepA_wrapped = new GH_Brep();
                if (!DA.GetData(0, ref brepA_wrapped)) return;

                var setB_wrapped = new List<GH_Brep>();
                if (!DA.GetDataList(1, setB_wrapped)) return;

                double tol = 0.001;
                if (!DA.GetData(2, ref tol)) return;

                var accurate = true;

                var brepATemp = brepA_wrapped.Value;

                var setBTemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                var bbA = new BoundingBox();

                if (bbCache.ContainsKey(brepATemp))
                {
                    bbA = bbCache[brepATemp];
                }
                else
                {
                    bbA = brepATemp.GetBoundingBox(accurate);
                    bbCache.Add(brepATemp, bbA);
                }

                var brepA = new Tuple<Brep, BoundingBox>(brepATemp, bbA);



                var setB = new List<Tuple<Brep, BoundingBox>>();
                {
                    foreach (Brep brep in setBTemp)
                    {
                        if (bbCache.ContainsKey(brep))
                        {
                            setB.Add(new Tuple<Brep, BoundingBox>(brep, bbCache[brep]));
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(accurate);
                            setB.Add(new Tuple<Brep, BoundingBox>(brep, box));
                            bbCache.Add(brep, box);
                        }
                    }
                }

                result = ComputeIntersection(brepA, setB, tol);
            }

            //Set output data
            if (result != null)
            {
                DA.SetDataList(0, result.Curves);
                DA.SetDataList(1, result.Points);
                DA.SetDataList(2, result.Indices);
            }
        }

        protected override void AfterSolveInstance()
        {
            base.AfterSolveInstance();
            bbCache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void BeforeSolveInstance()
        {
            base.BeforeSolveInstance();
            bbCache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void ValuesChanged()
        {
            base.ValuesChanged();
            bbCache = new Dictionary<Brep, BoundingBox>();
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
                return Properties.Resource.Fast_Brep_Brep_Intersection_Set;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("a96a570c-7c79-4071-ad19-c86bedac8f0f"); }
        }
    }
}