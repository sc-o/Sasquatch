using System;
using System.Threading.Tasks;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class TrimWithManyPlanes : GH_TaskCapableComponent<TrimWithManyPlanes.SolveResults>
    {
        /// <summary>
        /// Initializes a new instance of the TrimWithPlanes class.
        /// </summary>
        public TrimWithManyPlanes()
          : base("Trim With Many Planes", "TrimPlMany",
              "Trim breps using a set of planes",
              "Sasquatch", "Brep")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Brep", "B", "Brep to trim.", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Planes", "P", "Planes to trim brep with.", GH_ParamAccess.list);
            pManager.AddBooleanParameter("Plane Direction", "D", "True keeps geometry in negative direction of plane, False keeps geometry in positive direction.", GH_ParamAccess.item, true);
            pManager.AddBooleanParameter("Cap", "C", "True to cap geometry after trimming. Only caps solid geometry.", GH_ParamAccess.item, true);
            pManager.AddNumberParameter("Tolerance", "T", "Optional trim tolerance. Defaults to document tolerance.", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Trimmed Breps", "B", "Result of trimming", GH_ParamAccess.list);
        }

        public class SolveResults
        {
            public List<Brep> Trimmed { get; set; }
        }

        private static SolveResults ComputeTrim(Brep brep, List<Plane> planes, bool direction, bool cap, double tolerance)
        {
            SolveResults result = new SolveResults();

            if (!direction)
            {
                var flippedPlanes = new List<Plane>();
                foreach (var plane in planes)
                {
                    plane.Flip();
                    flippedPlanes.Add(plane);
                }
                planes = flippedPlanes;
            }

            bool trueCap = false;
            if (cap) trueCap = brep.IsSolid;

            var brepList = new List<Brep>
            {
                brep
            };

            foreach(var plane in planes)
            {
                var resultList = new List<Brep>();
                foreach(var b in brepList)
                {
                    var tempResults = b.Trim(plane, tolerance);

                    //if plane does not intersect brep, no results will be output. check to see what side of the plane the original brep is on to see if it should be retained.
                    if (tempResults.Length == 0)
                    {
                        var testPt = b.Edges[0].PointAtStart;
                        if (plane.DistanceTo(testPt) <= tolerance) tempResults = new Brep[] { b };
                    }

                    //add to results if cap is off, perform capping if cap is on.
                    if (!trueCap) resultList.AddRange(tempResults);
                    else
                    {
                        foreach (var tempResult in tempResults)
                        {
                            var cappedResult = tempResult.CapPlanarHoles(tolerance);
                            if (cappedResult != null)
                            {
                                if (cappedResult.SolidOrientation == BrepSolidOrientation.Inward) cappedResult.Flip();
                                resultList.Add(cappedResult);
                            }
                            else resultList.Add(tempResult);
                        }
                    }

                }
                brepList = new List<Brep>(resultList);
            }

            result.Trimmed = brepList;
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
                Brep brep = null;
                //if(!DA.GetData(0, ref brep)) return;

                var planes = new List<Plane>();
                //if(!DA.GetDataList(1, planes)) return;

                var direction = true;
                //DA.GetData(2, ref direction);

                var cap = true;
                //DA.GetData(3, ref cap);

                var tolerance = 0.001;
                //DA.GetData(4, ref tolerance);

                Task<SolveResults> task = null;
                if (DA.GetData(0, ref brep) && DA.GetDataList(1, planes) && DA.GetData(2, ref direction) && DA.GetData(3, ref cap) && DA.GetData(4, ref tolerance))
                {
                    task = Task.Run(() => ComputeTrim(brep, planes, direction, cap, tolerance), CancelToken);
                }
                TaskList.Add(task);
                return;
            }

            if (!GetSolveResults(DA, out SolveResults result))
            {
                var brep = new Brep();
                if (!DA.GetData(0, ref brep)) return;

                var planes = new List<Plane>();
                if (!DA.GetDataList(1, planes)) return;

                var direction = true;
                if(!DA.GetData(2, ref direction)) return;

                var cap = true;
                if(!DA.GetData(3, ref cap)) return;

                var tolerance = DocumentTolerance();
                if(!DA.GetData(4, ref tolerance)) return;

                result = ComputeTrim(brep, planes, direction, cap, tolerance);
            }

            if(result != null)
            {
                DA.SetDataList(0, result.Trimmed);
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
                return Properties.Resource.TrimWithPlanes;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("6a5517ae-7b08-4e29-bec9-7247ed844351"); }
        }
    }
}