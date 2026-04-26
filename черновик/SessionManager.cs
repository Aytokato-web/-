using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace черновик
{
    public static class SessionManager
    {
        public static User CurrentUser { get; set; }

        public static bool HasManagerAccess
        {
            get
            {
                return CurrentUser != null && CurrentUser.HasManagerAccess;
            }
        }
    }
}
