using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using Rhino.Geometry.Collections;

namespace Sasquatch
{
    public class CullCoVertices : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the CullCoVertices class.
        /// </summary>
        public CullCoVertices()
          : base("Cull Co-Vertices Brep", "CullCoVtx",
              "Culls all breps that share vertices.",
              "Sasquatch", "Brep")
        {
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            
            pManager.AddBrepParameter("Breps", "B", "Breps as list.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Tolerance", "T", "Absolute tolernace. Default is document tolerance.", GH_ParamAccess.item, DocumentTolerance());

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            
            pManager.AddBrepParameter("Breps", "B", "Breps as list with duplicates removed.", GH_ParamAccess.list);
            pManager.AddBooleanParameter("If Removed", "T/F", "Boolean vales of whether or not the brep at that index was removed", GH_ParamAccess.list);

        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {

            var breps = new List<Brep>();
            if (!DA.GetDataList(0, breps)) 
            {

                return;
            
            }

            var tol = 0.001;
            if (!DA.GetData(1, ref tol))
            {

                return;

            }

            var culledBreps = new List<Brep>();
            var tfValues = new List<Boolean>();
            var vertPoints = new List<List<Point3d>>();
            var brepVals = new List<BrepVertexList>();

            for (int i = 0; i < breps.Count; i++)
            {

                tfValues.Add(false);
                vertPoints.Add(new List<Point3d>());

            }

            for (int i = 0; i < breps.Count; i++)
            {

                brepVals.Add(breps[i].Vertices);

            }

            for (int i = 0; i < breps.Count; i++)
            {

                for (int j = 0; j < brepVals[i].Count; j++)
                {

                    vertPoints[i].Add(brepVals[i][j].Location);

                }

            }

            tfValues = UtilityFunctions.CullCoVertices(vertPoints,tol);

            for(int i = 0; i < tfValues.Count; i++)
            {

                if(tfValues[i] == false)
                {

                    culledBreps.Add(breps[i]);

                }

            }



            DA.SetDataList(0, culledBreps);
            DA.SetDataList(1, tfValues);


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
                return Properties.Resource.Cull_Co_Vertices_Brep;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("93ce5872-1c6a-42d8-ace4-7805792b1b6f"); }
        }
    }
}