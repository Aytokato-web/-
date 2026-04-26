using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace черновик
{
    public partial class Window1 : Window
    {
        private string selectedReportFilePath;

        public Window1()
        {
            InitializeComponent();
            ShowCurrentUser();
            ConfigureDashboard();
            LoadDashboardData();
        }

        private void ShowCurrentUser()
        {
            if (SessionManager.CurrentUser != null)
            {
                txtCurrentUser.Text = "Пользователь: " + SessionManager.CurrentUser.Login;
                txtCurrentRole.Text = "Роль: " + GetRoleDisplayName(SessionManager.CurrentUser.Role);
            }
            else
            {
                txtCurrentUser.Text = "Пользователь: не определён";
                txtCurrentRole.Text = "Роль: не определена";
            }
        }

        private void ConfigureDashboard()
        {
            bool hasManagerAccess = SessionManager.HasManagerAccess;

            btnEmployees.Visibility = hasManagerAccess ? Visibility.Visible : Visibility.Collapsed;
            btnTasks.Visibility = hasManagerAccess ? Visibility.Visible : Visibility.Collapsed;
            employeeReportPanel.Visibility = hasManagerAccess ? Visibility.Collapsed : Visibility.Visible;
            adminPanel.Visibility = hasManagerAccess ? Visibility.Visible : Visibility.Collapsed;

            txtTasksHeader.Text = hasManagerAccess ? "Все задачи сотрудников" : "Мои задачи";
            txtTasksDescription.Text = hasManagerAccess
                ? "После входа администратор и менеджер видят все задачи и журнал входов сотрудников."
                : "После входа сотрудник видит свои задачи, кто их назначил, сроки выполнения и может отправить отчёт.";
        }

        private void LoadDashboardData()
        {
            LoadTasks();
            LoadLoginActivity();
        }

        private void LoadTasks()
        {
            if (SessionManager.CurrentUser == null)
            {
                txtTasksEmpty.Visibility = Visibility.Visible;
                txtTasksEmpty.Text = "Пользователь не определён.";
                tasksGrid.ItemsSource = null;
                UpdateSelectedTaskInfo();
                return;
            }

            if (!SessionManager.HasManagerAccess && !SessionManager.CurrentUser.EmployeeId.HasValue)
            {
                txtTasksEmpty.Visibility = Visibility.Visible;
                txtTasksEmpty.Text = "Для текущего пользователя пока не назначен сотрудник в системе.";
                tasksGrid.ItemsSource = null;
                UpdateSelectedTaskInfo();
                return;
            }

            List<TaskItem> tasks = DatabaseHelper.GetTasksForDashboard(SessionManager.CurrentUser);
            tasksGrid.ItemsSource = tasks;
            txtTasksEmpty.Visibility = tasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateSelectedTaskInfo();
        }

        private void LoadLoginActivity()
        {
            if (!SessionManager.HasManagerAccess)
            {
                return;
            }

            InitializeLoginFilters();

            string selectedLogin = cmbLoginUsers.SelectedValue == null
                ? string.Empty
                : cmbLoginUsers.SelectedValue.ToString();

            DateTime? dateFrom = dpLoginDateFrom.SelectedDate;
            DateTime? dateTo = dpLoginDateTo.SelectedDate;

            List<LoginActivityItem> loginActivity = DatabaseHelper.GetLoginActivityByFilter(selectedLogin, dateFrom, dateTo);
            loginHistoryGrid.ItemsSource = loginActivity;
            txtLoginHistoryEmpty.Visibility = loginActivity.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void InitializeLoginFilters()
        {
            if (cmbLoginUsers.ItemsSource == null)
            {
                List<LoginActivityUserOption> users = DatabaseHelper.GetLoginActivityUsers();
                cmbLoginUsers.ItemsSource = users;
                cmbLoginUsers.SelectedIndex = 0;
            }

            if (!dpLoginDateFrom.SelectedDate.HasValue)
            {
                DateTime today = DateTime.Today;
                dpLoginDateFrom.SelectedDate = new DateTime(today.Year, today.Month, 1);
            }

            if (!dpLoginDateTo.SelectedDate.HasValue)
            {
                dpLoginDateTo.SelectedDate = DateTime.Today;
            }
        }

        private string GetRoleDisplayName(string role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return "Администратор";
            }

            if (string.Equals(role, "Manager", StringComparison.OrdinalIgnoreCase))
            {
                return "Менеджер";
            }

            return "Сотрудник";
        }

        private void TasksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedTaskInfo();
        }

        private void UpdateSelectedTaskInfo()
        {
            if (SessionManager.HasManagerAccess)
            {
                return;
            }

            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;

            if (selectedTask == null)
            {
                txtSelectedTaskInfo.Text = "Выберите задачу из списка выше.";
                txtCurrentReportInfo.Text = string.IsNullOrWhiteSpace(selectedReportFilePath)
                    ? "Отчёт пока не выбран."
                    : "Выбран файл: " + Path.GetFileName(selectedReportFilePath);
                txtEmployeeStatusInfo.Text = string.Empty;
                txtEmployeeReviewInfo.Text = string.Empty;
                return;
            }

            txtSelectedTaskInfo.Text = $"Выбрана задача: {selectedTask.Title}. Назначил: {selectedTask.CreatedByLogin}.";

            if (string.IsNullOrWhiteSpace(selectedReportFilePath))
            {
                txtCurrentReportInfo.Text = string.IsNullOrWhiteSpace(selectedTask.ReportFileName)
                    ? "Отчёт по задаче ещё не отправлен."
                    : "По задаче уже отправлен отчёт: " + selectedTask.ReportFileName;
            }
            else
            {
                txtCurrentReportInfo.Text = "Выбран файл: " + Path.GetFileName(selectedReportFilePath);
            }

            txtEmployeeStatusInfo.Text = string.IsNullOrWhiteSpace(selectedTask.ReportSubmittedAt)
                ? "Статус проверки: отчёт ещё не отправлен."
                : $"Статус проверки: {selectedTask.Status}. Отчёт отправлен: {selectedTask.ReportSubmittedAt}.";

            txtEmployeeReviewInfo.Text = string.IsNullOrWhiteSpace(selectedTask.ReviewComment)
                ? string.Empty
                : "Комментарий администратора: " + selectedTask.ReviewComment;
        }

        private void ChooseReport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите отчёт";
            dialog.Filter = "Документы|*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.txt;*.zip|Все файлы|*.*";

            if (dialog.ShowDialog() == true)
            {
                selectedReportFilePath = dialog.FileName;
                UpdateSelectedTaskInfo();
            }
        }

        private void SendReport_Click(object sender, RoutedEventArgs e)
        {
            TaskItem selectedTask = tasksGrid.SelectedItem as TaskItem;
            if (selectedTask == null)
            {
                MessageBox.Show("Сначала выберите задачу, по которой хотите отправить отчёт.");
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedReportFilePath) || !File.Exists(selectedReportFilePath))
            {
                MessageBox.Show("Выберите файл отчёта.");
                return;
            }

            if (string.Equals(selectedTask.Status, "Выполнена", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("По этой задаче уже принято решение «Выполнена». Повторная отправка отчёта не требуется.");
                return;
            }

            DatabaseHelper.SubmitTaskReport(selectedTask.Id, selectedReportFilePath);
            MessageBox.Show("Отчёт отправлен администратору на проверку.");
            selectedReportFilePath = null;
            LoadTasks();
        }

        private void ToggleProfilePanel_Click(object sender, RoutedEventArgs e)
        {
            ProfileWindow profileWindow = new ProfileWindow();
            profileWindow.Owner = this;
            profileWindow.ShowDialog();
        }

        private void ApplyLoginFilter_Click(object sender, RoutedEventArgs e)
        {
            if (dpLoginDateFrom.SelectedDate.HasValue &&
                dpLoginDateTo.SelectedDate.HasValue &&
                dpLoginDateFrom.SelectedDate.Value.Date > dpLoginDateTo.SelectedDate.Value.Date)
            {
                MessageBox.Show("Дата начала периода не может быть больше даты окончания.");
                return;
            }

            LoadLoginActivity();
        }

        private void btn21(object sender, RoutedEventArgs e)
        {
            Window2 nextWindow = new Window2();
            nextWindow.Show();
            Close();
        }

        private void btn4(object sender, RoutedEventArgs e)
        {
            Window3 nextWindow = new Window3();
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
    }
}
