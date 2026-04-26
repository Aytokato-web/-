using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Data.SQLite;

namespace черновик
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private bool isLoginPasswordVisible;

        public MainWindow()
        {
            InitializeComponent();
        }

        // кнопка для входа
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = GetCurrentLoginPassword().Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }

            User user = CheckUser(username, password);

            if (user != null)
            {
                SessionManager.CurrentUser = user;
                DatabaseHelper.LogLogin(user);

                Window1 nextWindow = new Window1();
                nextWindow.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Не верно введены логин и пароль");
            }
        }

        private User CheckUser(string username, string password)
        {
            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = @"SELECT id, Login, Role, EmployeeId
                                 FROM UsersName
                                 WHERE Login = @username AND Password = @password";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    command.Parameters.AddWithValue("@password", password);

                    using (SQLiteDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new User
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Login = reader["Login"].ToString(),
                                Role = reader["Role"].ToString(),
                                EmployeeId = reader["EmployeeId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["EmployeeId"])
                            };
                        }
                    }
                }
            }

            return null;
        }

        private string GetCurrentLoginPassword()
        {
            return isLoginPasswordVisible ? txtPasswordVisible.Text : txtpassword.Password;
        }

        private void ToggleLoginPassword_Click(object sender, RoutedEventArgs e)
        {
            if (isLoginPasswordVisible)
            {
                txtpassword.Password = txtPasswordVisible.Text;
                txtPasswordVisible.Visibility = Visibility.Collapsed;
                txtpassword.Visibility = Visibility.Visible;
                isLoginPasswordVisible = false;
            }
            else
            {
                txtPasswordVisible.Text = txtpassword.Password;
                txtPasswordVisible.Visibility = Visibility.Visible;
                txtpassword.Visibility = Visibility.Collapsed;
                isLoginPasswordVisible = true;
            }
        }
    }
}
