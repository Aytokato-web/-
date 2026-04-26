namespace черновик
{
    public class LoginActivityItem
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }
        public string LoginTime { get; set; }
    }

    public class LoginActivityUserOption
    {
        public string Login { get; set; }
        public string EmployeeName { get; set; }

        public string DisplayName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Login))
                {
                    return "Все сотрудники";
                }

                if (string.IsNullOrWhiteSpace(EmployeeName))
                {
                    return Login;
                }

                return EmployeeName + " (" + Login + ")";
            }
        }
    }
}
