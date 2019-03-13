using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FastTrimCrvBreps : GH_TaskCapableComponent<FastTrimCrvBreps.SolveResults>
    {
        Dictionary<Curve, BoundingBox> curveCache;
        Dictionary<Brep, BoundingBox> cutterCache;

        /// <summary>
        /// Initializes a new instance of the FastTrimCrvBreps class.
        /// </summary>
        public FastTrimCrvBreps()
          : base("Fast Trim Curve with Breps", "TrimCrv",
              "Splits and Trims a curve with a collection of breps. Multithreaded with bounding box check.",
              "Sasquatch", "Curve")
        {
            curveCache = new Dictionary<Curve, BoundingBox>();
            cutterCache = new Dictionary<Brep, BoundingBox>();
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve", "C", "Curve to split.", GH_ParamAccess.item);
            pManager.AddBrepParameter("Brep", "B", "Breps to use a splitting objects. Accepts open breps but results will always be filtered to the outside curve output.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Tolerance for splitting. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());
            pManager.AddNumberParameter("Angle Tolerance", "A", "Angle Tolerance for splitting. Default is document tolerance * 0.1", GH_ParamAccess.item, DocumentAngleTolerance() * 0.1);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Curves Inside", "Ci", "Resulting curves inside at least one closed brep.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Curve Outside", "Co", "Resulting curves outside of all closed breps.", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public List<Curve> Inside { get; set; }
            public List<Curve> Outside { get; set; }
        }

        private static SolveResults ComputeSplit(Curve curve, List<Tuple<Brep, BoundingBox>> cutters, double tolerance, double angleTolerance)
        {

            SolveResults results = new SolveResults();

            var curveBB = curve.GetBoundingBox(true);
            var parameters = new List<double>();
            Curve[] splitCurves;

            foreach(Tuple<Brep, BoundingBox> cutter in cutters)
            {
                if (!UtilityFunctions.Excludes(curveBB, cutter.Item2))
                {
                    Rhino.Geometry.Intersect.Intersection.CurveBrep(curve, cutter.Item1, tolerance, angleTolerance, out double[] t);
                    if(t != null && t.Length > 0) parameters.AddRange(t);
                }
            }

            if(parameters.Count > 0)
            {
                splitCurves = curve.Split(parameters);
            }
            else
            {
                splitCurves = new Curve[] { curve };
            }

            var curvesInside = new List<Curve>();
            var curvesOutside = new List<Curve>();

            foreach(Curve splitCurve in splitCurves)
            {
                Point3d p = splitCurve.PointAtNormalizedLength(0.5);
                bool inside = false;
                foreach (Tuple<Brep, BoundingBox> cutter in cutters)
                {
                    if (cutter.Item2.Contains(p))
                    {
                        if (cutter.Item1.IsSolid && cutter.Item1.IsPointInside(p, tolerance, true))
                        //if (cutter.Item1.IsSolid && UtilityFunctions.PointInBrep(cutter.Item1, p, tolerance, angleTolerance, true))
                        {
                            inside = true;
                            break;
                        }
                    }
                }

                if (inside) curvesInside.Add(splitCurve);
                else curvesOutside.Add(splitCurve);
            }

            results.Inside = curvesInside;
            results.Outside = curvesOutside;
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
                Curve curve = null;
                var wrappedCutters = new List<GH_Brep>();
                double tol = 0.001;
                double aTol = 0.01;

                bool accurate = true;

                Task<SolveResults> task = null;

                if (DA.GetData(0, ref curve) && DA.GetDataList(1, wrappedCutters) && DA.GetData(2, ref tol) && DA.GetData(2, ref aTol))
                {
                    List<Brep> cutters = new List<Brep>();
                    foreach (GH_Brep wrappedCutter in wrappedCutters) cutters.Add(wrappedCutter.Value);

                    var cutterBBs = new List<Tuple<Brep, BoundingBox>>();
                    foreach (Brep cutter in cutters)
                    {
                        if (cutterCache.ContainsKey(cutter))
                        {
                            cutterBBs.Add(new Tuple<Brep, BoundingBox>(cutter, cutterCache[cutter]));
                        }
                        else
                        {
                            BoundingBox box = cutter.GetBoundingBox(accurate);
                            cutterBBs.Add(new Tuple<Brep, BoundingBox>(cutter, box));
                            cutterCache.Add(cutter, box);
                        }
                    }

                    task = Task.Run(() => ComputeSplit(curve, cutterBBs, tol, aTol), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                Curve curve = null;
                var wrappedCutters = new List<GH_Brep>();
                double tol = 0.001;
                double aTol = 0.01;

                bool accurate = true;

                if (DA.GetData(0, ref curve) && DA.GetDataList(1, wrappedCutters) && DA.GetData(2, ref tol) && DA.GetData(2, ref aTol))
                {
                    List<Brep> cutters = new List<Brep>();
                    foreach (GH_Brep wrappedCutter in wrappedCutters) cutters.Add(wrappedCutter.Value);

                    var cutterBBs = new List<Tuple<Brep, BoundingBox>>();
                    foreach (Brep cutter in cutters)
                    {
                        if (cutterCache.ContainsKey(cutter))
                        {
                            cutterBBs.Add(new Tuple<Brep, BoundingBox>(cutter, cutterCache[cutter]));
                        }
                        else
                        {
                            BoundingBox box = cutter.GetBoundingBox(accurate);
                            cutterBBs.Add(new Tuple<Brep, BoundingBox>(cutter, box));
                            cutterCache.Add(cutter, box);
                        }
                    }

                    result = ComputeSplit(curve, cutterBBs, tol, aTol);
                }
                else return;
                
            }

            //Set output data
            if (result != null)
            {
                DA.SetDataList(0, result.Inside);
                DA.SetDataList(1, result.Outside);
            }
        }

        

        protected override void AfterSolveInstance()
        {
            base.AfterSolveInstance();
            curveCache = new Dictionary<Curve, BoundingBox>();
            cutterCache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void BeforeSolveInstance()
        {
            base.BeforeSolveInstance();
            curveCache = new Dictionary<Curve, BoundingBox>();
            cutterCache = new Dictionary<Brep, BoundingBox>();
        }

        protected override void ValuesChanged()
        {
            base.ValuesChanged();
            curveCache = new Dictionary<Curve, BoundingBox>();
            cutterCache = new Dictionary<Brep, BoundingBox>();
        }

        

        /**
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
                return Properties.Resource.FastTrimCrvBreps;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("a887b62d-a629-423e-a532-a7fb97a45847"); }
        }
    }
}