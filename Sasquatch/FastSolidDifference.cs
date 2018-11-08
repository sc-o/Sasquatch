using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using Rhino.Geometry.Intersect;

namespace Sasquatch
{
    public class FastSolidDifference : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the MyComponent1 class.
        /// </summary>
        public FastSolidDifference()
          : base("Fast Solid Difference", "FastSDiff",
              "Boolean Difference with inside-outside check",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddBrepParameter("Subtract From", "A", "Set to subtract from.", GH_ParamAccess.item);
            pManager.AddBrepParameter("Subtract With", "B", "Set to subtract with.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Subtraction tolerance", GH_ParamAccess.item, DocumentTolerance());
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBrepParameter("Result", "R", "Subtraction result.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Brep subtractFrom = new Brep();
            DA.GetData("Subtract From", ref subtractFrom);

            List<Brep> subtractWith = new List<Brep>();
            DA.GetDataList("Subtract With", subtractWith);
            
            double tol = DocumentTolerance();
            DA.GetData("Tolerance", ref tol);

            List<Brep> results = new List<Brep>();
            results.Add(subtractFrom);

            foreach (Brep cutter in subtractWith)
            {

                List<Brep> tempResults = new List<Brep>(results);

                foreach (Brep result in results)
                {
                    Relation relation = BrepBrep(cutter, cutter.GetBoundingBox(true), result);
                    if (relation == Relation.Inside)
                    {
                        tempResults.Remove(result);
                    }
                    else if (relation == Relation.Intersecting)
                    {
                        tempResults.Remove(result);
                        Brep[] tempResult = Brep.CreateBooleanDifference(result, cutter, tol);
                        if(tempResult != null) {
                            tempResults.AddRange(tempResult);
                        }
                    }
                }

                results = new List<Brep>(tempResults);
            }

            DA.SetDataList("Result", results);
        }

        private enum Relation
        {
            None = -1,
            Inside,
            Intersecting,
            Outside
        }

        private Relation BrepBrep(Brep brep, BoundingBox bbox, Brep b2)
        {
            BoundingBox boundingBox = b2.GetBoundingBox(true);
            if (!Excludes(bbox, boundingBox))
            {
                Curve[] array = null;
                Point3d[] array2 = null;
                Intersection.BrepBrep(brep, b2, 0.0001, out array, out array2);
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

        private bool Excludes(BoundingBox b0, BoundingBox b1)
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
            get { return new Guid("5f356923-0fdb-40ac-8786-caf8272203e1"); }
        }
    }
}