using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class FastBrepBrepIntersection : GH_TaskCapableComponent<FastBrepBrepIntersection.SolveResults>
    {

        Dictionary<Brep, BoundingBox> bbCache;

        /// <summary>
        /// Initializes a new instance of the FastBrepBrepIntersection class.
        /// </summary>
        public FastBrepBrepIntersection()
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
            pManager.AddBrepParameter("First Brep Set", "A", "First set of breps as list.", GH_ParamAccess.list);
            pManager.AddBrepParameter("Second Brep Set", "B", "Second set of breps as list.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for intersetion. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Intersection Curves", "C", "Intersection curves.", GH_ParamAccess.list);
            pManager.AddPointParameter("Intersection Points", "P", "Intersection points.", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public List<Curve> Curves { get; set; }
            public List<Point3d> Points { get; set; }
        }

        private static SolveResults ComputeIntersection(List<Tuple<Brep, BoundingBox>> breps1, List<Tuple<Brep, BoundingBox>> breps2, double tolerance)
        {

            SolveResults results = new SolveResults();
            var intCurves = new List<Curve>();
            var intPoints = new List<Point3d>();

            foreach(var brep1 in breps1)
            {
                foreach (var brep2 in breps2)
                {
                    if (!UtilityFunctions.Excludes(brep1.Item2, brep2.Item2))
                    {
                        lock (brep1.Item1) lock (brep2.Item1) {
                            Intersection.BrepBrep(brep1.Item1, brep2.Item1, tolerance, out Curve[] curves, out Point3d[] points);
                            if (curves != null && curves.Length > 0)
                            {
                                intCurves.AddRange(curves);
                            }
                            if (points != null && points.Length > 0)
                            {
                                intPoints.AddRange(points);
                            } 
                        }
                    }
                }
            }

            results.Curves = intCurves;
            results.Points = intPoints;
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
                var setA_wrapped = new List<GH_Brep>();

                var setB_wrapped = new List<GH_Brep>();

                double tol = 0.001;

                Task<SolveResults> task = null;

                if (DA.GetDataList(0, setA_wrapped) && DA.GetDataList(1, setB_wrapped) && DA.GetData(2, ref tol))
                {
                    var accurate = true;

                    var setATemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in setA_wrapped) setATemp.Add(wrapped_brep.Value);

                    var setBTemp = new List<Brep>();
                    foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                    var setA = new List<Tuple<Brep, BoundingBox>>();
                    {
                        foreach (Brep brep in setATemp)
                        {
                            if (bbCache.ContainsKey(brep))
                            {
                                setA.Add(new Tuple<Brep, BoundingBox>(brep, bbCache[brep]));
                            }
                            else
                            {
                                BoundingBox box = brep.GetBoundingBox(accurate);
                                setA.Add(new Tuple<Brep, BoundingBox>(brep, box));
                                bbCache.Add(brep, box);
                            }
                        }
                    }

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
                    task = Task.Run(() => ComputeIntersection(setA, setB, tol), CancelToken);
                }
                TaskList.Add(task);
                return;

            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                var setA_wrapped = new List<GH_Brep>();
                if (!DA.GetDataList(0, setA_wrapped)) return;

                var setB_wrapped = new List<GH_Brep>();
                if (!DA.GetDataList(1, setB_wrapped)) return;

                double tol = 0.001;
                if (!DA.GetData(2, ref tol)) return;

                var accurate = true;

                var setATemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in setA_wrapped) setATemp.Add(wrapped_brep.Value);

                var setBTemp = new List<Brep>();
                foreach (GH_Brep wrapped_brep in setB_wrapped) setBTemp.Add(wrapped_brep.Value);

                var setA = new List<Tuple<Brep, BoundingBox>>();
                {
                    foreach (Brep brep in setATemp)
                    {
                        if (bbCache.ContainsKey(brep))
                        {
                            setA.Add(new Tuple<Brep, BoundingBox>(brep, bbCache[brep]));
                        }
                        else
                        {
                            BoundingBox box = brep.GetBoundingBox(accurate);
                            setA.Add(new Tuple<Brep, BoundingBox>(brep, box));
                            bbCache.Add(brep, box);
                        }
                    }
                }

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

                result = ComputeIntersection(setA, setB, tol);
            }

            //Set output data
            if (result != null)
            {
                DA.SetDataList(0, result.Curves);
                DA.SetDataList(1, result.Points);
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
                return null;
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