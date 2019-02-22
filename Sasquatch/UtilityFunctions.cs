using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Rhino.Geometry;

namespace Sasquatch
{
    static class UtilityFunctions
    {
        public static List<Plane> CullCoPlanar(List<Plane> planes, double tolerance, double angleTolerance, bool cullOpposite)
        {
            int i = 0;
            while (i < planes.Count)
            {
                int j = i + 1;
                while(j < planes.Count)
                {
                    int relation = CoPlanar(planes[i], planes[j], tolerance, angleTolerance);
                    if (relation == 1 || (cullOpposite && relation == -1))
                    {
                        planes.RemoveAt(j);
                    }
                    else
                    {
                        j++;
                    }
                }
                i++;
            }
            return planes;
        }

        public static int CoPlanar(Plane plane1, Plane plane2, double tolerance, double angleTolerance)
        {
            //returns 1 if co-planar, -1 if co-planar but in opposite directions, or 0 if not co-planar.
            int relation = plane1.ZAxis.IsParallelTo(plane2.ZAxis, angleTolerance);
            if (relation == 1 || relation == -1)
            {
                if (Math.Abs(plane1.DistanceTo(plane2.Origin)) > tolerance)
                {
                    relation = 0;
                }
            }

            return relation;
        }
    }
}
