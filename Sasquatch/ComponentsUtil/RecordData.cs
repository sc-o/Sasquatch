using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class RecordData : GH_Component
    {

        List<List<object>> recordedData;
        bool resetToggle;
        bool reset;
        bool recordToggle;
        bool record;
        bool recOnResetToggle;
        bool recOnReset;

        /// <summary>
        /// Initializes a new instance of the RecordData class.
        /// </summary>
        public RecordData()
          : base("Record Data", "Record",
              "Records Data",
              "Sasquatch", "Utilities")
        {
            recordedData = new List<List<object>>();
            resetToggle = false;
            reset = false;
            recordToggle = false;
            record = false;
            recOnResetToggle = true;
            recOnReset = true;
        }

        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Data", "D", "Data to Record", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Record", "S", "True to Start Recording", GH_ParamAccess.item, true);
            pManager.AddBooleanParameter("Reset", "R", "True to reset data", GH_ParamAccess.item, false);
            pManager.AddBooleanParameter("Record First Data on Reset", "F", "True to record first set of data immediately after reset. False records next update to data", GH_ParamAccess.item, true);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Recorded Data", "D", "Recorded Data", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var data = new Object();
            if(!DA.GetData(0, ref data)) return;

            if(!DA.GetData(1, ref record)) return;

            if(!DA.GetData(2, ref reset)) return;

            if(!DA.GetData(3, ref recOnReset)) return;

            int count = DA.Iteration;

            if(reset && count == 0)
            {
                recordedData.Clear();
                recordedData.TrimExcess();
            }

            if(count >= recordedData.Count)
            {
                for(int i = 0; i < (count+1)-recordedData.Count; i++)
                recordedData.Add(new List<Object>());
            }

            if (((recOnReset && resetToggle && !reset) || (record && !resetToggle && !reset)) && recOnReset == recOnResetToggle && (record == recordToggle || recOnReset))
            {
                recordedData[count].Add(data);
            }

            DA.SetDataList(0, recordedData[count]);

        }

        protected override void AfterSolveInstance()
        {
            if (reset != resetToggle)
            {
                resetToggle = !resetToggle;
            }
            if(record != recordToggle)
            {
                recordToggle = !recordToggle;
            }
            if(recOnReset != recOnResetToggle)
            {
                recOnResetToggle = !recOnResetToggle;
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
                return Properties.Resource.RecordData;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("03d0617e-c042-42fc-982c-eb4d1da84d32"); }
        }
    }
}