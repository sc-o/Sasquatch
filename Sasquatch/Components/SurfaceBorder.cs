using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SurfaceBorder : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the SurfaceBorder class.
        /// </summary>
        public SurfaceBorder()
          : base("Surface Border", "Border",
              "Gets the exterior border and all interior borders of a trimmed or untrimmed surface.",
              "Sasquatch", "Analysis")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddSurfaceParameter("Surface", "S", "Surface to get border of", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddCurveParameter("Outer Border", "O", "Outer border of surface.", GH_ParamAccess.list);
            pManager.AddCurveParameter("Innter Border", "I", "Inner border of surface. Inner borders will be oriented in the opposite direction from the outer border. This is useful for offsets.", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            GH_Surface srf = null;
            if(!DA.GetData(0, ref srf)) return;

            Brep brep = null;
            GH_Convert.ToBrep(srf, ref brep, GH_Conversion.Both);

            List<Curve> outerBorder = new List<Curve>();
            List<Curve> innerBorder = new List<Curve>();

            if(brep != null && brep.Faces.Count == 1)
            {
                List<BrepLoop> loopList = new List<BrepLoop>();
                loopList.AddRange(brep.Faces[0].Loops);
                BrepLoop outerLoop = brep.Faces[0].OuterLoop;

                foreach(BrepLoop loop in loopList)
                {
                    if (loop == outerLoop) outerBorder.Add(loop.To3dCurve());
                    else innerBorder.Add(loop.To3dCurve());
                }

            }
            else if(brep.Faces.Count != 1)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Surface was not valid.");
            }

            DA.SetDataList(0, outerBorder);
            DA.SetDataList(1, innerBorder);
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
                return Properties.Resource.SurfaceBorder;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("2c345627-e9b3-4a7f-a76f-7897ccad2c8e"); }
        }
    }
}