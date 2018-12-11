using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Sasquatch
{
    public class GroupDocObjects : GH_Component
    {
        Rhino.RhinoDoc RhinoDocument;
        /// <summary>
        /// Initializes a new instance of the GroupDocObjects class.
        /// </summary>
        public GroupDocObjects()
          : base("Group Document Objects", "GroupObjs",
              "Groups lists of geometry within the document if the geometry is referenced geometry.",
              "Sasquatch", "Utilities")
        {
            RhinoDocument = Rhino.RhinoDoc.ActiveDoc;
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGeometryParameter("Geometry Objects", "O", "List of geometry objects to gorup in active document.", GH_ParamAccess.list);
            pManager.AddBooleanParameter("Activate", "A", "Set to true to activate grouping", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Ran", "R", "True if the component ran sucessfully. Doesn't necissarily mean geometry was grouped if the geometry could not be found", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<IGH_GeometricGoo> objs = new List<IGH_GeometricGoo>();
            if(!DA.GetDataList(0, objs)) return;

            bool activate = false;
            if(!DA.GetData(1, ref activate)) return;

            if (activate)
            {
                List<Guid> ids = new List<Guid>();
                foreach (IGH_GeometricGoo obj in objs)
                {
                    ids.Add(obj.ReferenceID);
                }

                RhinoDocument.Groups.Add(ids);
            }

            bool ran = false;
            if (activate) ran = true;

            DA.SetData(0, ran);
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
                return Properties.Resource.GroupInDocument;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("5d24a166-0148-48a6-9343-d92f74b81c50"); }
        }
    }
}