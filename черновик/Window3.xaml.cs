using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace черновик
{
    public class SQLiteHelper
    {
        public DataTable GetDataFromTable(string tableName)
        {
            DataTable dataTable = new DataTable();

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = $"SELECT * FROM {tableName}";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    dataTable.Load(reader);
                }
            }

            return dataTable;
        }
    }

    public partial class Window3 : Window
    {
        public Window3()
        {
            InitializeComponent();

            if (!SessionManager.HasManagerAccess)
            {
                MessageBox.Show("Раздел управления задачами доступен только администратору и менеджеру.");
                Window1 nextWindow = new Window1();
                nextWindow.Show();
                Close();
                return;
            }

            LoadData();
            ShowCurrentUser();
            LoadTasks();
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (tasksGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите задачу для удаления.");
                return;
            }

            TaskItem selectedTask = (TaskItem)tasksGrid.SelectedItem;

            MessageBoxResult result = MessageBox.Show(
                $"Удалить задачу \"{selectedTask.Title}\"?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand("DELETE FROM Tasks WHERE Id = @Id", connection))
            {
                DatabaseHelper.TryDeleteFile(selectedTask.ReportFilePath);
                command.Parameters.AddWithValue("@Id", selectedTask.Id);
                command.ExecuteNonQuery();
            }

            MessageBox.Show("Задача удалена.");
            LoadTasks();
        }

        private string GetStringValue(object dbValue)
        {
            if (dbValue == null || dbValue == DBNull.Value)
            {
                return string.Empty;
            }

            if (dbValue is byte[] bytes)
            {
                return Encoding.UTF8.GetString(bytes);
            }

            return dbValue.ToString();
        }

        private void LoadTasks()
        {
            List<TaskItem> tasks = new List<TaskItem>();

            using (SQLiteConnection connection = DatabaseHelper.OpenConnection())
            {
                string query = @"
                    SELECT
                        t.Id,
                        t.Title,
                        t.Description,
                        t.AssignedToEmployeeId,
                        t.CreatedByUserId,
                        t.Status,
                        t.CreatedAt,
                        t.DueDate,
                        t.ReportFileName,
                        t.ReportFilePath,
                        t.ReportSubmittedAt,
                        t.ReviewComment,
                        e.Name AS AssignedToName,
                        u.Login AS CreatedByLogin
                    FROM Tasks t
                    INNER JOIN Employees e ON t.AssignedToEmployeeId = e.Id
                    INNER JOIN UsersName u ON t.CreatedByUserId = u.id
                    ORDER BY t.Id DESC";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tasks.Add(new TaskItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Title = reader["Title"].ToString(),
                            Description = GetStringValue(reader["Description"]),
                            AssignedToEmployeeId = Convert.ToInt32(reader["AssignedToEmployeeId"]),
                            CreatedByUserId = Convert.ToInt32(reader["CreatedByUserId"]),
                            AssignedToName = reader["AssignedToName"].ToString(),
                            CreatedByLogin = reader["CreatedByLogin"].ToString(),
                            Status = reader["Status"].ToString(),
                            CreatedAt = DatabaseHelper.FormatDateTimeValue(reader["CreatedAt"].ToString()),
                            DueDate = DatabaseHelper.FormatDateTimeValue(reader["DueDate"].ToString()),
                            ReportFileName = reader["ReportFileName"] == DBNull.Value ? string.Empty : reader["ReportFileName"].ToString(),
                            ReportFilePath = reader["ReportFilePath"] == DBNull.Value ? string.Empty : reader["ReportFilePath"].ToString(),
                            ReportSubmittedAt = reader["ReportSubmittedAt"] == DBNull.Value ? string.Empty : DatabaseHelper.FormatDateTimeValue(reader["ReportSubmittedAt"].ToString()),
                            ReviewComment = reader["ReviewComment"] == DBNull.Value ? string.Empty : reader["ReviewComment"].ToString()
                        });
                    }
                }
            }

            tasksGrid.ItemsSource = tasks;
            txtTasksEmpty.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateSelectedTaskReviewInfo();
        }

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            Window5 addTaskWindow = new Window5();
            bool? result = addTaskWindow.ShowDialog();

            if (result == true)
            {
                LoadTasks();
            }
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

        private void btn3(object sender, RoutedEventArgs e)
        {
            Window1 nextWindow = new Window1();
            nextWindow.Show();
            Close();
        }

        private void btn21(object sender, RoutedEventArgs e)
        {
            Window2 nextWindow = new Window2();
            nextWindow.Show();
            Close();
        }

        private void btn1(object sender, RoutedEventArgs e)
        {
            SessionManager.CurrentUser = null;

            MainWindow nextWindow = new MainWindow();
            nextWindow.Show();
            Close();
        }

        private void LoadData()
        {
            SQLiteHelper sqliteHelper = new SQLiteHelper();
            sqliteHelper.GetDataFromTable("TablPris");
        }

        private void TasksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedTaskReviewInfo();
        }

        private void UpdateSelectedTaskReviewInfo()
        {
            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;
            if (selectedTask == null)
            {
                txtSelectedTaskReview.Text = "Задача пока не выбрана.";
                txtSelectedReportMeta.Text = "Информация по файлу появится после выбора задачи.";
                txtReviewComment.Text = string.Empty;
                UpdateReportButtons(false);
                return;
            }

            txtSelectedTaskReview.Text =
                $"Задача: {selectedTask.Title}. Сотрудник: {selectedTask.AssignedToName}. Назначил: {selectedTask.CreatedByLogin}.";

            txtSelectedReportMeta.Text = string.IsNullOrWhiteSpace(selectedTask.ReportFileName)
                ? (string.IsNullOrWhiteSpace(selectedTask.ReportSubmittedAt)
                    ? "Файл отчёта пока не прикреплён."
                    : $"Файл отчёта удалён. Последняя отправка была: {selectedTask.ReportSubmittedAt}. Текущий статус задачи: {selectedTask.Status}.")
                : $"Файл: {selectedTask.ReportFileName}. Отправлен: {selectedTask.ReportSubmittedAt}. Текущий статус задачи: {selectedTask.Status}.";

            txtReviewComment.Text = selectedTask.ReviewComment ?? string.Empty;
            UpdateReportButtons(!string.IsNullOrWhiteSpace(selectedTask.ReportFilePath));
        }

        private void UpdateReportButtons(bool hasReport)
        {
            btnOpenReport.IsEnabled = hasReport;
            btnDeleteReport.IsEnabled = hasReport;
            btnApproveTask.IsEnabled = hasReport;
            btnRevisionTask.IsEnabled = hasReport;
            btnRejectTask.IsEnabled = hasReport;
        }

        private void OpenReport_Click(object sender, RoutedEventArgs e)
        {
            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;
            if (selectedTask == null)
            {
                MessageBox.Show("Сначала выберите задачу.");
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedTask.ReportFilePath))
            {
                MessageBox.Show("У выбранной задачи пока нет прикреплённого отчёта.");
                return;
            }

            FileInfo reportFile = new FileInfo(selectedTask.ReportFilePath);
            if (!reportFile.Exists)
            {
                MessageBox.Show("Файл отчёта не найден.");
                return;
            }

            ProcessStartInfo startInfo = new ProcessStartInfo(reportFile.FullName)
            {
                UseShellExecute = true
            };

            Process.Start(startInfo);
        }

        private void DeleteReport_Click(object sender, RoutedEventArgs e)
        {
            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;
            if (selectedTask == null)
            {
                MessageBox.Show("Сначала выберите задачу.");
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedTask.ReportFilePath))
            {
                MessageBox.Show("У выбранной задачи нет файла для удаления.");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить файл отчёта по задаче \"{selectedTask.Title}\"?",
                "Удаление файла",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            DatabaseHelper.DeleteTaskReport(selectedTask.Id, selectedTask.Status);
            MessageBox.Show("Файл отчёта удалён.");
            LoadTasks();
        }

        private void ApproveTask_Click(object sender, RoutedEventArgs e)
        {
            ApplyTaskReview("Выполнена", false);
        }

        private void ReturnForRevision_Click(object sender, RoutedEventArgs e)
        {
            ApplyTaskReview("На доработку", true);
        }

        private void RejectTask_Click(object sender, RoutedEventArgs e)
        {
            ApplyTaskReview("Не выполнена", true);
        }

        private void ApplyTaskReview(string status, bool commentRequired)
        {
            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;
            if (selectedTask == null)
            {
                MessageBox.Show("Сначала выберите задачу.");
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedTask.ReportFilePath))
            {
                MessageBox.Show("У задачи нет отчёта для проверки.");
                return;
            }

            string reviewComment = txtReviewComment.Text.Trim();
            if (commentRequired && string.IsNullOrWhiteSpace(reviewComment))
            {
                MessageBox.Show("Добавьте комментарий для сотрудника.");
                return;
            }

            DatabaseHelper.UpdateTaskReview(selectedTask.Id, status, reviewComment);
            MessageBox.Show("Решение по задаче сохранено.");
            LoadTasks();
        }
    }
}
