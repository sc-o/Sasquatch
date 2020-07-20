using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Grasshopper;
using Grasshopper.Kernel;

namespace Sasquatch
{
    public class SasquatchLicense : GH_AssemblyPriority
    {

#if LIMITED
        public static bool LimitedLicense = true;
#else
        public static bool LimitedLicense = false;
#endif

        public static DateTime Expiration = new DateTime(2019, 4, 1);

        public override GH_LoadingInstruction PriorityLoad()
        {
            Instances.ComponentServer.AddCategoryIcon("Sasquatch", Properties.Resource.Sasquatch16x16);

            if (LimitedLicense) {

                System.Windows.Forms.MessageBox.Show("A development build of Sasquatch by Scott Overall and SHoP Architects has been detected. Please visit https://www.food4rhino.com/app/sasquatch-utilities for the latest public release of Sasquatch if this message has been received in error.");
                return GH_LoadingInstruction.Proceed;

                /**
                DateTime netTime = DateTime.MaxValue;

                try
                {
                    netTime = GetNistTime();
                } catch(Exception e)
                {
                    Console.WriteLine("An error occurred: '{0}'", e);
                    netTime = DateTime.MaxValue;
                }

                if (netTime != DateTime.MaxValue && netTime < Expiration)
                {
                    System.Windows.Forms.MessageBox.Show("Sasquatch by SHoP Architects is licensed until " + Expiration.ToString("D") + ".");
                    return GH_LoadingInstruction.Proceed;
                }
                else
                {
                    System.Windows.Forms.MessageBox.Show("Sasquatch by SHoP Architects has expired or you are not connected to the internet. Please connect to the internet or contact spo@shoparc.com for an updated license.");
                    return GH_LoadingInstruction.Abort;
                }
                **/
            }
            else
            {
                return GH_LoadingInstruction.Proceed;
            }
        }

        public static DateTime GetNistTime()
        {
            DateTime dateTime = DateTime.MaxValue;

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create("http://nist.time.gov/actualtime.cgi?lzbc=siqm9b");
            request.Method = "GET";
            request.Accept = "text/html, application/xhtml+xml, */*";
            request.UserAgent = "Mozilla/5.0 (compatible; MSIE 10.0; Windows NT 6.1; Trident/6.0)";
            request.ContentType = "application/x-www-form-urlencoded";
            request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore); //No caching
            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            if (response.StatusCode == HttpStatusCode.OK)
            {
                StreamReader stream = new StreamReader(response.GetResponseStream());
                string html = stream.ReadToEnd();//<timestamp time=\"1395772696469995\" delay=\"1395772696469995\"/>
                string time = Regex.Match(html, @"(?<=\btime="")[^""]*").Value;
                double milliseconds = Convert.ToInt64(time) / 1000.0;
                dateTime = new DateTime(1970, 1, 1).AddMilliseconds(milliseconds).ToLocalTime();
            }

            return dateTime;
        }
    }
}
