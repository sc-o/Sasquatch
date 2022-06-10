using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class GroupByRange : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the GroupByRange class.
        /// </summary>
        public GroupByRange()
          : base("Group by Range", "GroupRange",
              "Groups a list of numeric data into the least number of groups where all members fall within a given range.",
              "Sasquatch", "Utilities")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {

            pManager.AddNumberParameter("Sorted Values","SV", "Sorted Values as a list", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Domain Size", "DS", "Domain Size", GH_ParamAccess.item);

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddIntegerParameter("Group Count", "GC", "Group Count", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Start Index", "SI", "Start Index", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<double> values = new List<double>();
            var size = 0;

            if (!DA.GetDataList(0, values))
                return;
            if (!DA.GetData(1,ref size))
                return;

            List<int> groupSizeList = new List<int>();
            List<int> groupStartList = new List<int>();
            List<double> valueListCopy = new List<double>(values);
            int count = 0;

            while (valueListCopy.Count > 0 && count < 100)
            {
                int groupSize = 1;
                int groupStart = 0;

                //Start with each item in the list
                for (int i = 0; i < valueListCopy.Count; i++)
                {
                    double target = valueListCopy[i] + size;
                    int tempGroupSize = 1;
                    //iterate through the rest of the list
                    if (i < valueListCopy.Count - 1)
                    {
                        for (int j = i + 1; j < valueListCopy.Count; j++)
                        {
                            if (valueListCopy[j] <= target)
                            {
                                tempGroupSize++;
                            }
                        }
                    }

                    if (tempGroupSize > groupSize)
                    {
                        groupSize = tempGroupSize;
                        groupStart = i;
                    }

                }

                groupSizeList.Add(groupSize);
                groupStartList.Add(values.IndexOf(valueListCopy[groupStart]));
                valueListCopy.RemoveRange(groupStart, groupSize);
                count++;
            }

            DA.SetDataList(0, groupSizeList);
            DA.SetDataList(1, groupStartList);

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
            get { return new Guid("bac5e52b-c1f1-4992-ae5a-a761cf9217d0"); }
        }
    }
}