using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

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

            pManager.AddNumberParameter("Values","V", "Values as a list", GH_ParamAccess.list);
            pManager.AddGenericParameter("Items", "I", "Items to cluster concurrently", GH_ParamAccess.list);
            pManager.AddIntegerParameter("Domain Size", "DS", "Domain Size", GH_ParamAccess.item);

        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddNumberParameter("Clustered Values", "CV", "Clustered values", GH_ParamAccess.tree);
            pManager.AddGenericParameter("Clustered Items", "CI", "Concurrently clustered items", GH_ParamAccess.tree);
            pManager.AddIntegerParameter("Index Map", "IM", "Index map", GH_ParamAccess.list);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {

            List<double> values = new List<double>();
            List<Object> items = new List<Object>();
            var size = 0;

            if (!DA.GetDataList(0, values))
                return;
            if (!DA.GetDataList(1, items))
                return;
            if (!DA.GetData(2, ref size))
                return;

            double[] valueArray = values.ToArray();
            Object[] itemsArray = items.ToArray();
            Array.Sort(valueArray, itemsArray);


            List<int> groupSizeList = new List<int>();
            List<int> groupStartList = new List<int>();
            List<double> valueListCopy = new List<double>(valueArray);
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

                var valueArrayList = new List<double>();

                for (int i = 0; i < valueArray.Length; i++)
                    {

                        valueArrayList.Add(valueArray[i]);

                    }
                groupStartList.Add(valueArrayList.IndexOf(valueListCopy[groupStart]));
                valueListCopy.RemoveRange(groupStart, groupSize);
                count++;

            }

            int[] groupSizeArray = groupSizeList.ToArray();
            int[] groupStartArray = groupStartList.ToArray();
            Array.Sort(groupStartArray, groupSizeArray);

            var grp = new List<int>();
            var ctr = 0;

            for (int i = 0; i < groupStartArray.Length; i++)
            {
                
                for(int j = 0; j < groupSizeArray[i]; j++)
                {

                    grp.Add(ctr);

                }

                ctr++;

            }

            var grpReal = new List<int>();

            for (int i = 0; i < valueArray.Length; i++)
            {

                for (int j = 0; j < valueArray.Length; j++)
                {
                    if (values[i].Equals(valueArray[j]))
                    {

                        grpReal.Add(grp[j]);

                    }

                }

            }

            DA.SetDataList(2, grpReal);

            var valueClusters = new GH_Structure<GH_Number>();
            var objectClusters = new GH_Structure<GH_Goo<Object>>();

            for(int i = 0; i < grpReal.Count; i++)
            {
                for (int j = 0; j < groupSizeArray.Length; j++)
                {

                    int[] path = new int[] { DA.Iteration, j };

                    if (grpReal[i].Equals(j))
                    {

                        valueClusters.Append(new GH_Number(values[i]), new GH_Path(path));
                        objectClusters.Append(new GH_Goo<Object>(items[i]), new GH_Path(path));

                    }

                }

            }

            DA.SetDataTree(0, valueClusters);
            DA.SetDataTree(1, objectClusters);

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