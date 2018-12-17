using System;
using System.Collections.Generic;

using Grasshopper.Kernel;
using Rhino.Geometry;

namespace Sasquatch
{
    public class SunAngle : GH_Component
    {
        /// <summary>
        /// Initializes a new instance of the SunAngle class.
        /// </summary>
        public SunAngle()
          : base("Sun Angle", "SunAngle",
              "Lightweight sun angle solver.",
              "Sasquatch", "Vector")
        {
        }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            pManager.AddIntegerParameter("Year", "Y", "Year, 1900-2100. Impact on final angle is minimal.", GH_ParamAccess.item, 2000);
            pManager.AddIntegerParameter("Month", "M", "Month, 1-12", GH_ParamAccess.item, 6);
            pManager.AddIntegerParameter("Day", "D", "Day, 1-31", GH_ParamAccess.item, 21);
            pManager.AddNumberParameter("Hour", "H", "Hour, 0-24. Supports decimal hours", GH_ParamAccess.item, 9.0);
            pManager.AddNumberParameter("UTC Offset", "T", "UTC Offset of Timezone.", GH_ParamAccess.item, -4.0);
            pManager.AddNumberParameter("Latitude", "Lat", "Latitude. North is positive, south is negative.", GH_ParamAccess.item, 40.7128);
            pManager.AddNumberParameter("Longitude", "Lon", "Longitude. East is positive, west is negative", GH_ParamAccess.item, -74.0060);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            pManager.AddVectorParameter("Sun Vector", "V", "Sun Vector. Points towards the sun location. A negative Z component indicates that the sun has set.", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            int year = 2000;
            if (!DA.GetData(0, ref year)) return;

            int month = 6;
            if (!DA.GetData(1, ref month)) return;

            int day = 21;
            if (!DA.GetData(2, ref day)) return;

            double hourDecimal = 9.0;
            if (!DA.GetData(3, ref hourDecimal)) return;

            double utcOffset = 0;
            if (!DA.GetData(4, ref utcOffset)) return;

            double lat = 0.0;
            if (!DA.GetData(5, ref lat)) return;

            double lon = 0.0;
            if (!DA.GetData(6, ref lon)) return;

            int hour = (int)hourDecimal;

            int minute = (int)((hourDecimal % 1) * 60);

            int second = (int)Math.Round(((((hourDecimal % 1) * 60) % 1) * 60));

            var dateTime = new DateTime(year, month, day, hour, minute, second);
            dateTime = dateTime.AddHours(-utcOffset);

            var position = SunPosition.CalculateSunPosition(dateTime, lat, lon);
            double z = Math.Sin(position.Altitude);
            double hyp = Math.Cos(position.Altitude);
            double y = hyp * Math.Cos(position.Azimuth);
            double x = hyp * Math.Sin(position.Azimuth);

            double alt = position.Altitude * (90.0 / Math.PI);
            double azi = position.Azimuth * (90.0 / Math.PI);

            DA.SetData(0, new Vector3d(x, y, z));
        }

        public static class SunPosition
        {
            public struct Position
            {
                public double Altitude { get; set; }
                public double Azimuth { get; set; }
            }
            private const double Deg2Rad = Math.PI / 90.0;
            private const double Rad2Deg = 90.0 / Math.PI;

            /*! 
             * \brief Calculates the sun light. 
             * 
             * CalcSunPosition calculates the suns "position" based on a 
             * given date and time in local time, latitude and longitude 
             * expressed in decimal degrees. It is based on the method 
             * found here: 
             * http://www.astro.uio.no/~bgranslo/aares/calculate.html 
             * The calculation is only satisfiably correct for dates in 
             * the range March 1 1900 to February 28 2100. 
             * \param dateTime Time and date in local time. 
             * \param latitude Latitude expressed in decimal degrees. 
             * \param longitude Longitude expressed in decimal degrees. 
             */
            public static Position CalculateSunPosition(
                DateTime dateTime, double latitude, double longitude)
            {
                // Convert to UTC  
                //dateTime = dateTime.ToUniversalTime();

                // Number of days from J2000.0.  
                double julianDate = 366 * dateTime.Year -
                    (int)((7.0 / 4.0) * (dateTime.Year +
                    (int)((dateTime.Month + 9.0) / 12.0))) +
                    (int)((275.0 * dateTime.Month) / 9.0) +
                    dateTime.Day - 730530.5;

                double julianCenturies = julianDate / 36525.0;

                // Sidereal Time  
                double siderealTimeHours = 6.6974 + 2400.0013 * julianCenturies;

                double siderealTimeUT = siderealTimeHours +
                    (366.2422 / 365.2422) * (double)dateTime.TimeOfDay.TotalHours;

                double siderealTime = siderealTimeUT * 15 + longitude;

                // Refine to number of days (fractional) to specific time.  
                julianDate += (double)dateTime.TimeOfDay.TotalHours / 24.0;
                julianCenturies = julianDate / 36525.0;

                // Solar Coordinates  
                double meanLongitude = CorrectAngle(Deg2Rad *
                    (280.466 + 36000.77 * julianCenturies));

                double meanAnomaly = CorrectAngle(Deg2Rad *
                    (357.529 + 35999.05 * julianCenturies));

                double equationOfCenter = Deg2Rad * ((1.915 - 0.005 * julianCenturies) *
                    Math.Sin(meanAnomaly) + 0.02 * Math.Sin(2 * meanAnomaly));

                double elipticalLongitude =
                    CorrectAngle(meanLongitude + equationOfCenter);

                double obliquity = (23.439 - 0.013 * julianCenturies) * Deg2Rad;

                // Right Ascension  
                double rightAscension = Math.Atan2(
                    Math.Cos(obliquity) * Math.Sin(elipticalLongitude),
                    Math.Cos(elipticalLongitude));

                double declination = Math.Asin(
                    Math.Sin(rightAscension) * Math.Sin(obliquity));

                // Horizontal Coordinates  
                double hourAngle = CorrectAngle(siderealTime * Deg2Rad) - rightAscension;

                if (hourAngle > Math.PI)
                {
                    hourAngle -= 2 * Math.PI;
                }

                double altitude = Math.Asin(Math.Sin(latitude * Deg2Rad) *
                    Math.Sin(declination) + Math.Cos(latitude * Deg2Rad) *
                    Math.Cos(declination) * Math.Cos(hourAngle));

                // Nominator and denominator for calculating Azimuth  
                // angle. Needed to test which quadrant the angle is in.  
                double aziNom = -Math.Sin(hourAngle);
                double aziDenom =
                    Math.Tan(declination) * Math.Cos(latitude * Deg2Rad) -
                    Math.Sin(latitude * Deg2Rad) * Math.Cos(hourAngle);

                double azimuth = Math.Atan(aziNom / aziDenom);

                if (aziDenom < 0) // In 2nd or 3rd quadrant  
                {
                    azimuth += Math.PI;
                }
                else if (aziNom < 0) // In 4th quadrant  
                {
                    azimuth += 2 * Math.PI;
                }

                // Altitude  
                // Console.WriteLine("Altitude: " + altitude * Rad2Deg);  

                // Azimuth  
                //Console.WriteLine("Azimuth: " + azimuth * Rad2Deg);  

                return new Position { Altitude = altitude, Azimuth = azimuth};
            }

            /*! 
            * \brief Corrects an angle. 
            * 
            * \param angleInRadians An angle expressed in radians. 
            * \return An angle in the range 0 to 2*PI. 
            */
            private static double CorrectAngle(double angleInRadians)
            {
                if (angleInRadians < 0)
                {
                    return 2 * Math.PI - (Math.Abs(angleInRadians) % (2 * Math.PI));
                }
                else if (angleInRadians > 2 * Math.PI)
                {
                    return angleInRadians % (2 * Math.PI);
                }
                else
                {
                    return angleInRadians;
                }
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
                return null;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid
        {
            get { return new Guid("fc557389-2b01-469c-8b8c-ecb96e4f47d4"); }
        }
    }
}