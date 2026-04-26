using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace черновик
{
    internal static class DatabaseHelper
    {
        private const string DatabaseFileName = "login.db";

        public static string GetDatabasePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DatabaseFileName);
        }

        public static string GetConnectionString()
        {
            return $"Data Source={GetDatabasePath()};Version=3;";
        }

        public static SQLiteConnection OpenConnection()
        {
            SQLiteConnection connection = new SQLiteConnection(GetConnectionString());
            connection.Open();
            return connection;
        }

        public static void EnsureApplicationSchema()
        {
            using (SQLiteConnection connection = OpenConnection())
            {
                EnsureColumnExists(connection, "UsersName", "Role", "TEXT NOT NULL DEFAULT 'Employee'");
                EnsureColumnExists(connection, "UsersName", "EmployeeId", "INTEGER");
                EnsureColumnExists(connection, "Tasks", "ReportFileName", "TEXT");
                EnsureColumnExists(connection, "Tasks", "ReportFilePath", "TEXT");
                EnsureColumnExists(connection, "Tasks", "ReportSubmittedAt", "TEXT");
                EnsureColumnExists(connection, "Tasks", "ReviewComment", "TEXT");
                EnsureLoginActivityTable(connection);
                SeedDefaultRoles(connection);
                SeedEmployeeLinks(connection);
            }
        }

        public static void LogLogin(User user)
        {
            if (user == null)
            {
                return;
            }

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"INSERT INTO LoginActivity (UserId, Login, Role, LoginTime)
                  VALUES (@userId, @login, @role, @loginTime)", connection))
            {
                command.Parameters.AddWithValue("@userId", user.Id);
                command.Parameters.AddWithValue("@login", user.Login);
                command.Parameters.AddWithValue("@role", user.Role ?? "Employee");
                command.Parameters.AddWithValue("@loginTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                command.ExecuteNonQuery();
            }
        }

        public static string GetStringValue(object dbValue)
        {
            if (dbValue == null || dbValue == DBNull.Value)
            {
                return string.Empty;
            }

            if (dbValue is byte[] bytes)
            {
                return System.Text.Encoding.UTF8.GetString(bytes);
            }

            return dbValue.ToString();
        }

        public static string FormatDateTimeValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            DateTime parsedValue;
            string[] formats =
            {
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd",
                "dd.MM.yyyy HH:mm:ss",
                "dd.MM.yyyy"
            };

            if (DateTime.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsedValue))
            {
                return parsedValue.ToString("dd.MM.yyyy HH:mm");
            }

            if (DateTime.TryParse(value, out parsedValue))
            {
                return parsedValue.ToString("dd.MM.yyyy HH:mm");
            }

            return value;
        }

        public static List<TaskItem> GetTasksForDashboard(User user)
        {
            List<TaskItem> tasks = new List<TaskItem>();

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(connection))
            {
                command.CommandText = @"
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
                    INNER JOIN UsersName u ON t.CreatedByUserId = u.id";

                if (user != null && !user.HasManagerAccess)
                {
                    command.CommandText += " WHERE t.AssignedToEmployeeId = @employeeId";
                    command.Parameters.AddWithValue("@employeeId", user.EmployeeId);
                }

                command.CommandText += " ORDER BY t.DueDate, t.Id DESC";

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
                            CreatedAt = FormatDateTimeValue(reader["CreatedAt"].ToString()),
                            DueDate = FormatDateTimeValue(reader["DueDate"].ToString()),
                            ReportFileName = reader["ReportFileName"] == DBNull.Value ? string.Empty : reader["ReportFileName"].ToString(),
                            ReportFilePath = reader["ReportFilePath"] == DBNull.Value ? string.Empty : reader["ReportFilePath"].ToString(),
                            ReportSubmittedAt = reader["ReportSubmittedAt"] == DBNull.Value ? string.Empty : FormatDateTimeValue(reader["ReportSubmittedAt"].ToString()),
                            ReviewComment = reader["ReviewComment"] == DBNull.Value ? string.Empty : reader["ReviewComment"].ToString()
                        });
                    }
                }
            }

            return tasks;
        }

        public static string GetReportsDirectory()
        {
            string reportsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TaskReports");
            Directory.CreateDirectory(reportsDirectory);
            return reportsDirectory;
        }

        public static bool TryValidateStrongPassword(string password, out string validationMessage)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                validationMessage = "Введите пароль.";
                return false;
            }

            if (password.Length < 8)
            {
                validationMessage = "Пароль должен содержать минимум 8 символов.";
                return false;
            }

            if (!Regex.IsMatch(password, @"\p{Lu}"))
            {
                validationMessage = "Пароль должен содержать хотя бы одну заглавную букву.";
                return false;
            }

            if (!Regex.IsMatch(password, @"[^\p{L}\p{Nd}]"))
            {
                validationMessage = "Пароль должен содержать хотя бы один специальный символ.";
                return false;
            }

            validationMessage = string.Empty;
            return true;
        }

        public static bool UserLoginExists(string login)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT COUNT(*)
                  FROM UsersName
                  WHERE lower(Login) = lower(@login)", connection))
            {
                command.Parameters.AddWithValue("@login", login);
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        public static bool EmployeeEmailExists(string email)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT COUNT(*)
                  FROM Employees
                  WHERE lower(Email) = lower(@email)", connection))
            {
                command.Parameters.AddWithValue("@email", email);
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        public static void AddEmployeeWithUser(
            byte[] photoBytes,
            string fullName,
            string position,
            string email,
            string login,
            string password)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    using (SQLiteCommand employeeCommand = new SQLiteCommand(
                        @"INSERT INTO Employees
                          (Photo, Name, Position, Email, Status, WorkTime, TasksCompleted, TotalTasks, OverworkedTime)
                          VALUES
                          (@Photo, @Name, @Position, @Email, @Status, @WorkTime, @TasksCompleted, @TotalTasks, @OverworkedTime);
                          SELECT last_insert_rowid();", connection, transaction))
                    {
                        employeeCommand.Parameters.AddWithValue("@Photo", photoBytes);
                        employeeCommand.Parameters.AddWithValue("@Name", fullName);
                        employeeCommand.Parameters.AddWithValue("@Position", position);
                        employeeCommand.Parameters.AddWithValue("@Email", email);
                        employeeCommand.Parameters.AddWithValue("@Status", "Не в сети");
                        employeeCommand.Parameters.AddWithValue("@WorkTime", "Входов пока не было");
                        employeeCommand.Parameters.AddWithValue("@TasksCompleted", 0);
                        employeeCommand.Parameters.AddWithValue("@TotalTasks", 0);
                        employeeCommand.Parameters.AddWithValue("@OverworkedTime", "—");

                        int employeeId = Convert.ToInt32(employeeCommand.ExecuteScalar());

                        using (SQLiteCommand userCommand = new SQLiteCommand(
                            @"INSERT INTO UsersName (Login, Password, Role, EmployeeId)
                              VALUES (@Login, @Password, 'Employee', @EmployeeId)", connection, transaction))
                        {
                            userCommand.Parameters.AddWithValue("@Login", login);
                            userCommand.Parameters.AddWithValue("@Password", password);
                            userCommand.Parameters.AddWithValue("@EmployeeId", employeeId);
                            userCommand.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public static UserProfileInfo GetUserProfile(int userId)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT
                        u.Id AS UserId,
                        u.Login,
                        u.Role,
                        COALESCE(e.Name, '') AS FullName,
                        COALESCE(e.Position, '') AS Position,
                        e.Photo
                  FROM UsersName u
                  LEFT JOIN Employees e ON e.Id = u.EmployeeId
                  WHERE u.Id = @userId", connection))
            {
                command.Parameters.AddWithValue("@userId", userId);

                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new UserProfileInfo
                    {
                        UserId = Convert.ToInt32(reader["UserId"]),
                        Login = reader["Login"].ToString(),
                        Role = reader["Role"].ToString(),
                        FullName = reader["FullName"].ToString(),
                        Position = reader["Position"].ToString(),
                        PhotoBytes = reader["Photo"] == DBNull.Value ? null : (byte[])reader["Photo"]
                    };
                }
            }
        }

        public static void UpdateUserPassword(int userId, string newPassword)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"UPDATE UsersName
                  SET Password = @password
                  WHERE Id = @userId", connection))
            {
                command.Parameters.AddWithValue("@password", newPassword);
                command.Parameters.AddWithValue("@userId", userId);
                command.ExecuteNonQuery();
            }
        }

        public static string SaveTaskReportFile(int taskId, string sourceFilePath)
        {
            string reportsDirectory = GetReportsDirectory();
            string originalFileName = Path.GetFileName(sourceFilePath);
            string safeFileName = $"{taskId}_{DateTime.Now:yyyyMMddHHmmss}_{originalFileName}";
            string destinationPath = Path.Combine(reportsDirectory, safeFileName);
            File.Copy(sourceFilePath, destinationPath, true);
            return destinationPath;
        }

        public static void SubmitTaskReport(int taskId, string sourceFilePath)
        {
            string destinationPath = SaveTaskReportFile(taskId, sourceFilePath);

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"UPDATE Tasks
                  SET ReportFileName = @reportFileName,
                      ReportFilePath = @reportFilePath,
                      ReportSubmittedAt = @reportSubmittedAt,
                      ReviewComment = '',
                      Status = 'На проверке'
                  WHERE Id = @taskId", connection))
            {
                command.Parameters.AddWithValue("@reportFileName", Path.GetFileName(sourceFilePath));
                command.Parameters.AddWithValue("@reportFilePath", destinationPath);
                command.Parameters.AddWithValue("@reportSubmittedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                command.Parameters.AddWithValue("@taskId", taskId);
                command.ExecuteNonQuery();
            }
        }

        public static void UpdateTaskReview(int taskId, string status, string reviewComment)
        {
            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"UPDATE Tasks
                  SET Status = @status,
                      ReviewComment = @reviewComment
                  WHERE Id = @taskId", connection))
            {
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@reviewComment", reviewComment ?? string.Empty);
                command.Parameters.AddWithValue("@taskId", taskId);
                command.ExecuteNonQuery();
            }
        }

        public static void DeleteTaskReport(int taskId, string currentStatus)
        {
            string reportFilePath = string.Empty;

            using (SQLiteConnection connection = OpenConnection())
            {
                using (SQLiteCommand selectCommand = new SQLiteCommand(
                    @"SELECT ReportFilePath
                      FROM Tasks
                      WHERE Id = @taskId", connection))
                {
                    selectCommand.Parameters.AddWithValue("@taskId", taskId);

                    object result = selectCommand.ExecuteScalar();
                    reportFilePath = result == null || result == DBNull.Value
                        ? string.Empty
                        : result.ToString();
                }

                TryDeleteFile(reportFilePath);

                bool resetWorkflow = string.Equals(currentStatus, "На проверке", StringComparison.OrdinalIgnoreCase);
                string updateQuery = resetWorkflow
                    ? @"UPDATE Tasks
                        SET ReportFileName = '',
                            ReportFilePath = '',
                            ReportSubmittedAt = '',
                            ReviewComment = '',
                            Status = 'Новая'
                        WHERE Id = @taskId"
                    : @"UPDATE Tasks
                        SET ReportFileName = '',
                            ReportFilePath = ''
                        WHERE Id = @taskId";

                using (SQLiteCommand updateCommand = new SQLiteCommand(updateQuery, connection))
                {
                    updateCommand.Parameters.AddWithValue("@taskId", taskId);
                    updateCommand.ExecuteNonQuery();
                }
            }
        }

        public static void TryDeleteFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            if (!File.Exists(filePath))
            {
                return;
            }

            try
            {
                File.Delete(filePath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        public static List<LoginActivityItem> GetRecentLoginActivity(int limit)
        {
            List<LoginActivityItem> items = new List<LoginActivityItem>();

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT
                        la.Id,
                        COALESCE(e.Name, '') AS EmployeeName,
                        la.Login,
                        la.Role,
                        la.LoginTime
                  FROM LoginActivity la
                  LEFT JOIN UsersName u ON u.Id = la.UserId
                  LEFT JOIN Employees e ON e.Id = u.EmployeeId
                  ORDER BY LoginTime DESC
                  LIMIT @limit", connection))
            {
                command.Parameters.AddWithValue("@limit", limit);

                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new LoginActivityItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            EmployeeName = reader["EmployeeName"].ToString(),
                            Login = reader["Login"].ToString(),
                            Role = reader["Role"].ToString(),
                            LoginTime = FormatDateTimeValue(reader["LoginTime"].ToString())
                        });
                    }
                }
            }

            return items;
        }

        public static List<LoginActivityUserOption> GetLoginActivityUsers()
        {
            List<LoginActivityUserOption> items = new List<LoginActivityUserOption>();
            items.Add(new LoginActivityUserOption
            {
                Login = string.Empty,
                EmployeeName = "Все сотрудники"
            });

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT DISTINCT
                        la.Login,
                        COALESCE(e.Name, '') AS EmployeeName
                  FROM LoginActivity la
                  LEFT JOIN UsersName u ON u.Id = la.UserId
                  LEFT JOIN Employees e ON e.Id = u.EmployeeId
                  ORDER BY EmployeeName, la.Login", connection))
            using (SQLiteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new LoginActivityUserOption
                    {
                        Login = reader["Login"].ToString(),
                        EmployeeName = reader["EmployeeName"].ToString()
                    });
                }
            }

            return items;
        }

        public static List<LoginActivityItem> GetLoginActivityByFilter(string login, DateTime? dateFrom, DateTime? dateTo)
        {
            List<LoginActivityItem> items = new List<LoginActivityItem>();

            using (SQLiteConnection connection = OpenConnection())
            using (SQLiteCommand command = new SQLiteCommand(connection))
            {
                command.CommandText = @"
                    SELECT
                        la.Id,
                        COALESCE(e.Name, '') AS EmployeeName,
                        la.Login,
                        la.Role,
                        la.LoginTime
                    FROM LoginActivity la
                    LEFT JOIN UsersName u ON u.Id = la.UserId
                    LEFT JOIN Employees e ON e.Id = u.EmployeeId
                    WHERE 1 = 1";

                if (!string.IsNullOrWhiteSpace(login))
                {
                    command.CommandText += " AND la.Login = @login";
                    command.Parameters.AddWithValue("@login", login);
                }

                if (dateFrom.HasValue)
                {
                    command.CommandText += " AND la.LoginTime >= @dateFrom";
                    command.Parameters.AddWithValue("@dateFrom", dateFrom.Value.Date.ToString("yyyy-MM-dd 00:00:00"));
                }

                if (dateTo.HasValue)
                {
                    command.CommandText += " AND la.LoginTime <= @dateTo";
                    command.Parameters.AddWithValue("@dateTo", dateTo.Value.Date.ToString("yyyy-MM-dd 23:59:59"));
                }

                command.CommandText += " ORDER BY la.LoginTime DESC";

                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new LoginActivityItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            EmployeeName = reader["EmployeeName"].ToString(),
                            Login = reader["Login"].ToString(),
                            Role = reader["Role"].ToString(),
                            LoginTime = FormatDateTimeValue(reader["LoginTime"].ToString())
                        });
                    }
                }
            }

            return items;
        }

        private static void EnsureColumnExists(SQLiteConnection connection, string tableName, string columnName, string columnDefinition)
        {
            bool columnExists = false;

            using (SQLiteCommand command = new SQLiteCommand($"PRAGMA table_info({tableName})", connection))
            using (SQLiteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (string.Equals(reader["name"].ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        columnExists = true;
                        break;
                    }
                }
            }

            if (!columnExists)
            {
                using (SQLiteCommand command = new SQLiteCommand(
                    $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDefinition}", connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private static void EnsureLoginActivityTable(SQLiteConnection connection)
        {
            using (SQLiteCommand command = new SQLiteCommand(
                @"CREATE TABLE IF NOT EXISTS LoginActivity (
                    Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    Login TEXT NOT NULL,
                    Role TEXT NOT NULL,
                    LoginTime TEXT NOT NULL
                  )", connection))
            {
                command.ExecuteNonQuery();
            }
        }

        private static void SeedDefaultRoles(SQLiteConnection connection)
        {
            using (SQLiteCommand adminCommand = new SQLiteCommand(
                @"UPDATE UsersName
                  SET Role = 'Admin'
                  WHERE lower(Login) = 'admin@mail.ru'", connection))
            {
                adminCommand.ExecuteNonQuery();
            }

            using (SQLiteCommand managerCommand = new SQLiteCommand(
                @"UPDATE UsersName
                  SET Role = 'Manager'
                  WHERE lower(Login) = 'apex@mail.ru'", connection))
            {
                managerCommand.ExecuteNonQuery();
            }

            using (SQLiteCommand employeeCommand = new SQLiteCommand(
                @"UPDATE UsersName
                  SET Role = 'Employee'
                  WHERE Role IS NULL OR trim(Role) = ''", connection))
            {
                employeeCommand.ExecuteNonQuery();
            }
        }

        private static void SeedEmployeeLinks(SQLiteConnection connection)
        {
            using (SQLiteCommand emailMatchCommand = new SQLiteCommand(
                @"UPDATE UsersName
                  SET EmployeeId = (
                      SELECT e.Id
                      FROM Employees e
                      WHERE lower(e.Email) = lower(UsersName.Login)
                      LIMIT 1
                  )
                  WHERE (EmployeeId IS NULL OR EmployeeId = 0)
                    AND Role = 'Employee'
                    AND EXISTS (
                        SELECT 1
                        FROM Employees e
                        WHERE lower(e.Email) = lower(UsersName.Login)
                    )", connection))
            {
                emailMatchCommand.ExecuteNonQuery();
            }

            using (SQLiteCommand idMatchCommand = new SQLiteCommand(
                @"UPDATE UsersName
                  SET EmployeeId = id
                  WHERE (EmployeeId IS NULL OR EmployeeId = 0)
                    AND Role = 'Employee'
                    AND EXISTS (
                        SELECT 1
                        FROM Employees e
                        WHERE e.Id = UsersName.id
                    )", connection))
            {
                idMatchCommand.ExecuteNonQuery();
            }
        }
    }
}
