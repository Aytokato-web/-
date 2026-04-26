using System;
using System.Collections.Generic;
using System.Data.SQLite;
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

namespace черновик
{
    /// <summary>
    /// Логика взаимодействия для Window5.xaml
    /// </summary>
    public partial class Window5 : Window
    {
        public Window5()
        {
            InitializeComponent();
            LoadEmployees();
        }

        private void LoadEmployees()
        {
            List<Employee> employees = new List<Employee>();

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = "SELECT Id, Name FROM Employees ORDER BY Name";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        employees.Add(new Employee
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"].ToString()
                        });
                    }
                }
            }

            cmbEmployees.ItemsSource = employees;
        }

        private void SaveTask_Click(object sender, RoutedEventArgs e)
        {
            string title = txtTitle.Text.Trim();
            string description = txtDescription.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Введите название задачи");
                return;
            }

            if (cmbEmployees.SelectedValue == null)
            {
                MessageBox.Show("Выберите сотрудника");
                return;
            }

            if (dpDueDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите срок выполнения");
                return;
            }

            if (SessionManager.CurrentUser == null)
            {
                MessageBox.Show("Текущий пользователь не определён");
                return;
            }

            int assignedToEmployeeId = Convert.ToInt32(cmbEmployees.SelectedValue);
            int createdByUserId = SessionManager.CurrentUser.Id;
            string status = "Новая";
            string createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string dueDate = dpDueDate.SelectedDate.Value.ToString("yyyy-MM-dd");

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = @"INSERT INTO Tasks
                         (Title, Description, AssignedToEmployeeId, CreatedByUserId, Status, CreatedAt, DueDate)
                         VALUES
                         (@title, @description, @assignedToEmployeeId, @createdByUserId, @status, @createdAt, @dueDate)";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@title", title);
                    command.Parameters.AddWithValue("@description", description);
                    command.Parameters.AddWithValue("@assignedToEmployeeId", assignedToEmployeeId);
                    command.Parameters.AddWithValue("@createdByUserId", createdByUserId);
                    command.Parameters.AddWithValue("@status", status);
                    command.Parameters.AddWithValue("@createdAt", createdAt);
                    command.Parameters.AddWithValue("@dueDate", dueDate);

                    command.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Задача успешно добавлена");
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

   
