using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL.Constants
{
    public enum ProjectActionEnum : int
    {
        ForwardProject = 1,
        ApprovedOrCompleted = 2,
        Closed = 3,
        Observation = 10,
        ObservationRectified = 11,
        Information = 12
    }
}
