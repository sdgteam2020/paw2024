using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL.Constants
{
    //Status with Action mapping enum
    public enum StatusActionsMappingEnum : int
    {
        NewProjectDDGIT_ForwardProj =1,
        IPAStageDDGIT_ApprovedOrCompleted = 53,
        WhitelistingCompletedDDGIT_ApprovedOrCompleted = 88,
        RemoteTestACG_ApprovedOrCompleted = 78,
        Hosted_ApprovedOrCompleted=103,
        NewProjectsHQDGISAIOrML_ForwardProj= 159
    }
}
