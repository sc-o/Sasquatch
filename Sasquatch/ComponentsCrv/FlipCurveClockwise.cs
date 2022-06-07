using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class FlipCurveClockwise : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the FlipCurveClockwise class.
        /// </summary>
        public FlipCurveClockwise()
          : base("Flip Curve Clockwise", "Clockwise",
              "Flips curves clockwise or counterclockwise relative to a base plane",
              "Sasquatch", "Curve")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddCurveParameter("Curve", "C", "Curve to check. Curve can be either open or closed. Curve will be converted to a polyline, for some complex curves it may help to convert manually.", GH_ParamAccess.item);
            pManager.AddPlaneParameter("Plane", "P", "Base plane for clockwise check.", GH_ParamAccess.item, Plane.WorldXY);
            pManager.AddBooleanParameter("Clockwise Direction", "D", "True to orient clockwise, fase to orient counterclockwise.", GH_ParamAccess.item, true);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Flipped Curve", "C", "Curve flipped to be clockwise or counter clockwise. Curve will not be flipped if it was already in the correct direction", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Was Flipped", "F", "True if curve was flipped, false if it was already in the correct direction.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            Curve curve = null;
            if(!DA.GetData(0, ref curve)) return;

            var plane = Plane.Unset;
            if(!DA.GetData(1, ref plane)) return;

            bool clockwise = true;
            if(!DA.GetData(2, ref clockwise)) return;

            bool reverse = false;
            
            //curve must be converted to a polyline
            PolylineCurve pC = curve.ToPolyline(0, 0, 0, 0, 0, 0, 0, 0, true);

            if (pC.TryGetPolyline(out Polyline pLine))
            {
                pLine.DeleteShortSegments(DocumentTolerance() *0.1);
                if (pLine.Count >= 3)
                {
                    var angleSum = 0.0;
                    bool closed = pLine.IsClosed;
                    int endSub = 2;
                    if (closed) endSub = 1;
                    for (int i = 0; i < pLine.Count - endSub; i++)
                    {
                        var vec1 = new Vector3d(pLine[i + 1] - pLine[i]);
                        var vec2 = Vector3d.Unset;

                        if (i + 2 == pLine.Count) vec2 = new Vector3d(pLine[1] - pLine[i + 1]);
                        else vec2 = new Vector3d(pLine[i + 2] - pLine[i + 1]);

                        var angle = Vector3d.VectorAngle(vec1, vec2, plane);
                        if (angle > Math.PI) angle = -(2 * Math.PI - angle);
                        angleSum += angle;
                    }
                    if ((angleSum > 0 && clockwise) || (angleSum < 0 && !clockwise)) reverse = true;
                    if (Math.Abs(angleSum) < 0.01)
                    {
                        reverse = false;
                        AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve could not be flipped. Curve may be self-intersecting. Try converting curve to a polyline manualy if this message is being received in error.");
                    }
                    if (reverse) curve.Reverse();
                }
                else
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve could not be flipped. Curve may be a straight line. Try converting curve to a polyline manually if this message is being received in error.");
                }
            }
            else
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Curve could not be flipped. Try converting curve to a polyline manually if this message is being received in error.");
            }
            DA.SetData(0, curve);
            DA.SetData(1, reverse);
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
                return Properties.Resource.FlipCurveClockwise;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("c67d52e7-7dd7-4785-a4bc-bd7af57790d1"); }
        }
    }
}