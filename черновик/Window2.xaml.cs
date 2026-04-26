using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Data;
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
using System.Windows.Shapes;
using System.IO;

namespace черновик
{
    /// <summary>
    /// Логика взаимодействия для Window2.xaml
    /// </summary>
    

    public partial class Window2 : Window
    {
        public Window2()
        {
            InitializeComponent();

            if (!SessionManager.HasManagerAccess)
            {
                MessageBox.Show("Раздел сотрудников доступен только администратору и менеджеру.");
                Window1 nextWindow = new Window1();
                nextWindow.Show();
                Close();
                return;
            }

            LoadEmployees();
            ShowCurrentUser();
        }

        //кнопки бок панели!
        private void btn21(object sender, RoutedEventArgs e)
        {
        //оставим пустым (на всякий)
        }
        private void btn1(object sender, RoutedEventArgs e)
        {
            SessionManager.CurrentUser = null;
            MainWindow nextWindow = new MainWindow();
            nextWindow.Show();
            this.Close();
        }
        private void btn3(object sender, RoutedEventArgs e)
        {
            Window1 nextWindow = new Window1();
            nextWindow.Show();
            this.Close();
        }
        private void btn4(object sender, RoutedEventArgs e)
        {
            Window3 nextWindow = new Window3();
            nextWindow.Show();
            this.Close();
        }
        private void ShowCurrentUser()
        {
            if (SessionManager.CurrentUser != null)
            {
                txtCurrentUser.Text = "Пользователь: " + SessionManager.CurrentUser.Login;
            }
            else
            {
                txtCurrentUser.Text = "Пользователь: не определён";
            }
        }
        private void AddEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            Window4 addEmployeeWindow = new Window4();

            if (addEmployeeWindow.ShowDialog() == true)
            {
                LoadEmployees();
            }
        }
        private void DeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            if (EmployeeListView.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника для удаления.");
                return;
            }

            Employee selectedEmployee = (Employee)EmployeeListView.SelectedItem;

            MessageBoxResult result = MessageBox.Show(
                $"Удалить сотрудника {selectedEmployee.Name}?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = "DELETE FROM Employees WHERE Id = @Id";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", selectedEmployee.Id);
                    command.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Сотрудник удалён.");

            LoadEmployees(); // обновляем список
        }
        private BitmapImage ConvertByteArrayToImage(byte[] imageBytes)
        {
            if (imageBytes == null || imageBytes.Length == 0)
                return null;

            BitmapImage bitmapImage = new BitmapImage();
            using (MemoryStream memoryStream = new MemoryStream(imageBytes))
            {
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memoryStream;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
            }
            return bitmapImage;
        }
        private void LoadEmployees()
        {
            List<Employee> employees = new List<Employee>();

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = @"
                    SELECT
                        e.Id,
                        e.Name,
                        e.Position,
                        e.Email,
                        e.Photo,
                        (
                            SELECT COUNT(*)
                            FROM Tasks t
                            WHERE t.AssignedToEmployeeId = e.Id
                        ) AS TotalTasksCount,
                        (
                            SELECT COUNT(*)
                            FROM Tasks t
                            WHERE t.AssignedToEmployeeId = e.Id
                              AND t.Status IN ('Выполнена', 'Завершена', 'Закрыта')
                        ) AS CompletedTasksCount,
                        (
                            SELECT MAX(la.LoginTime)
                            FROM UsersName u
                            LEFT JOIN LoginActivity la ON la.UserId = u.Id
                            WHERE u.EmployeeId = e.Id
                               OR lower(u.Login) = lower(e.Email)
                        ) AS LastLoginTime
                    FROM Employees e
                    ORDER BY e.Name";
                SQLiteCommand command = new SQLiteCommand(query, connection);
                SQLiteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    byte[] imageBytes = reader["Photo"] as byte[];  // Извлекаем байты изображения
                    BitmapImage image = ConvertByteArrayToImage(imageBytes);  // Преобразуем байты в Bitmapimage
                    string lastLoginRaw = reader["LastLoginTime"] == DBNull.Value ? string.Empty : reader["LastLoginTime"].ToString();
                    string lastLogin = string.IsNullOrWhiteSpace(lastLoginRaw)
                        ? "Входов пока не было"
                        : DatabaseHelper.FormatDateTimeValue(lastLoginRaw);

                    employees.Add(new Employee
                    {
                        Id = Convert.ToInt32(reader["Id"]),
                        Name = reader["Name"].ToString(),
                        Position = reader["Position"].ToString(),
                        Email = reader["Email"].ToString(),
                        Status = GetEmployeeStatus(lastLoginRaw),
                        WorkTime = lastLogin,
                        LastLogin = lastLogin,
                        TasksCompleted = Convert.ToInt32(reader["CompletedTasksCount"]),
                        TotalTasks = Convert.ToInt32(reader["TotalTasksCount"]),
                        OverworkedTime = "—",
                        Photo = image // Привязываем BitmapImage
                    });
                }
            }

            EmployeeListView.ItemsSource = employees;  // Отображаем сотрудников в ListView
            txtEmployeesEmpty.Visibility = employees.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private string GetEmployeeStatus(string lastLoginRaw)
        {
            if (string.IsNullOrWhiteSpace(lastLoginRaw))
            {
                return "Не в сети";
            }

            DateTime lastLoginTime;
            if (!DateTime.TryParse(lastLoginRaw, out lastLoginTime))
            {
                return "Был вход";
            }

            return lastLoginTime.Date == DateTime.Today ? "Заходил сегодня" : "Не в сети";
        }

       
    }

    public class Employee
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Position { get; set; }
        public string Email { get; set; }
        public string Status { get; set; }
        public string WorkTime { get; set; }
        public string LastLogin { get; set; }
        public int TasksCompleted { get; set; }
        public int TotalTasks { get; set; }
        public string OverworkedTime { get; set; }
        public BitmapImage Photo { get; set; }
    }

}

