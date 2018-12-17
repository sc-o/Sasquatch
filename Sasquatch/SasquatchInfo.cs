using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace Sasquatch
{
    public class SasquatchInfo : GH_AssemblyInfo
    {
        public override string Name
        {
            get
            {
                return "Sasquatch";
            }
        }
        public override Bitmap Icon
        {
            get
            {
                //Return a 24x24 pixel bitmap to represent this GHA library.
                return Properties.Resource.Sasquatch;
            }
        }
        public override string Description
        {
            get
            {
                //Return a short string describing the purpose of this GHA library.
                return "Assorted general-purpose tools for Grasshopper";
            }
        }
        public override Guid Id
        {
            get
            {
                return new Guid("d245ad73-c64f-494b-90c5-026bd3de00a2");
            }
        }

        public override string AuthorName
        {
            get
            {
                //Return a string identifying you or your company.
                return "Scott Overall, SHoP Architects";
            }
        }
        public override string AuthorContact
        {
            get
            {
                //Return a string representing your preferred contact details.
                return "scott.overall@gmail.com";
            }
        }
    }
}
