using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using Rhino.DocObjects;

namespace Sasquatch
{
    public class RenameBlock : GH_Component
    {

        Rhino.RhinoDoc RhinoDocument;
        /// <summary>
        /// Initializes a new instance of the RenameBlock class.
        /// </summary>
        public RenameBlock()
          : base("Rename Block", "RenameBlk",
              "Renames blocks inside the active document.",
              "Sasquatch", "Utilities")
        {
            RhinoDocument = Rhino.RhinoDoc.ActiveDoc;
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Original Name", "O", "Name of the block to change.", GH_ParamAccess.item);
            pManager.AddTextParameter("New Name", "N", "New Name of block instance.", GH_ParamAccess.item);
            pManager.AddTextParameter("New Description", "D", "Optional description of block. If nothing is input here, the original description will be used", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Activate", "A", "Set to True to activate block renaming.", GH_ParamAccess.item);
            pManager[2].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Ran", "R", "Set to true if renaming succeeded", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string oldName = null;
            if(!DA.GetData(0, ref oldName)) return;

            string newName = null;
            if(!DA.GetData(1, ref newName)) return;

            string newDescription = null;
            bool description = DA.GetData(2, ref newDescription);

            bool activate = false;
            if(!DA.GetData(3, ref activate)) return;

            InstanceDefinition block = RhinoDocument.InstanceDefinitions.Find(oldName);

            bool success = false;

            if (activate && description)
            {
                success = RhinoDocument.InstanceDefinitions.Modify(block, newName, newDescription, true);
            }
            else if(activate && !description)
            {
                success = RhinoDocument.InstanceDefinitions.Modify(block, newName, block.Description, true);
            }

            DA.SetData(0, success);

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
                return Properties.Resource.RenameBlock;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("d621bb04-437e-4a57-8456-6b5f7a206abf"); }
        }
    }
}