using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL.Constants
{
    public enum HostTypeEnum : int
    {
        ADN = 1,
        LAN = 2,
        Internet = 3,
        Standalone = 4,
        ADNAndStandalone = 5,
        ADNAndInternet = 6
    }
}
