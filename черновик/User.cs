using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace черновик
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }
        public int? EmployeeId { get; set; }

        public bool HasManagerAccess
        {
            get
            {
                return string.Equals(Role, "Admin", System.StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(Role, "Manager", System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public class UserProfileInfo
    {
        public int UserId { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Position { get; set; }
        public byte[] PhotoBytes { get; set; }
    }

}
