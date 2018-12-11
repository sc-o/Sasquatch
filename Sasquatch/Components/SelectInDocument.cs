using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SelectInDocument : GH_Component
    {
        Rhino.RhinoDoc RhinoDocument;
        public bool unselect;
        /// <summary>
        /// Initializes a new instance of the SelectInDocument class.
        /// </summary>
        public SelectInDocument()
          : base("Select In Document", "Select",
              "Selects objects in Rhino Document if they are referenced objects.",
              "Sasquatch", "Utilities")
        {
            RhinoDocument = Rhino.RhinoDoc.ActiveDoc;
            unselect = false;
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("unselectSelInDoc", unselect);
            return base.Write(writer);
        }

        public override bool Read(GH_IReader reader)
        {
            reader.TryGetBoolean("unselectSelInDoc", ref unselect);
            return base.Read(reader);
        }

        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            ToolStripMenuItem unselectMenuItem = Menu_AppendItem(menu, "De-select currently selected objects before selecting new objects", Menu_UnselectClicked, true, unselect);
        }

        private void Menu_UnselectClicked(Object sender, EventArgs e)
        {
            this.RecordUndoEvent("Select Setting");
            unselect = !unselect;
            //this.ExpireSolution(true);
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGeometryParameter("Geometry Object", "O", "Geometry object to select in active document.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Select", "S", "Set to true to select geometry", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddBooleanParameter("Ran", "R", "True if the component ran sucessfully. Doesn't necissarily mean geometry was selected if the geometry could not be found or was hidden", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            IGH_GeometricGoo geo = null;
            bool data = DA.GetData(0, ref geo);

            bool run = false;
            if(!DA.GetData(1, ref run)) return;

            if(unselect && run && DA.Iteration == 0)
            {
                RhinoDocument.Objects.UnselectAll();
            }

            if(run && data)
            {
                RhinoDocument.Objects.Select(geo.ReferenceID);
            }

            bool ran = false;
            if (run) ran = true;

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
                return Properties.Resource.SelectObjects;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("375058cf-ab10-470c-97c3-5cc065eb05e5"); }
        }
    }
}