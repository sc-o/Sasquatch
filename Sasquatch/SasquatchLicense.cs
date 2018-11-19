using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Grasshopper.Kernel;

namespace Sasquatch
{
    public class SasquatchLicense : GH_AssemblyPriority
    {
        public override GH_LoadingInstruction PriorityLoad()
        {
            //throw new NotImplementedException();
            bool limitedLicense = false;

            if (limitedLicense) {
                DateTime licenseDate = new DateTime(2019, 4, 1);

                if (DateTime.Now < licenseDate)
                {
                    System.Windows.Forms.MessageBox.Show("Sasquatch by SHoP Architects is licensed until " + licenseDate.ToString("D") + ".");
                    return GH_LoadingInstruction.Proceed;
                }
                else
                {
                    System.Windows.Forms.MessageBox.Show("Sasquatch by SHoP Architects has expired. Please contact spo@shoparc.com for an updated license.");
                    return GH_LoadingInstruction.Abort;
                }
            }
            else
            {
                return GH_LoadingInstruction.Proceed;
            }
        }
    }
}
