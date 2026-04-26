using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace черновик
{
    public partial class ProfileWindow : Window
    {
        private bool isNewPasswordVisible;
        private bool isConfirmPasswordVisible;

        public ProfileWindow()
        {
            InitializeComponent();
            LoadUserProfile();
        }

        private void LoadUserProfile()
        {
            if (SessionManager.CurrentUser == null)
            {
                MessageBox.Show("Текущий пользователь не определён.");
                Close();
                return;
            }

            UserProfileInfo profile = DatabaseHelper.GetUserProfile(SessionManager.CurrentUser.Id);
            if (profile == null)
            {
                txtProfileFullName.Text = "Профиль не найден";
                txtProfilePosition.Text = string.Empty;
                txtProfileLogin.Text = "Логин: " + SessionManager.CurrentUser.Login;
                txtProfileRole.Text = "Роль: " + GetRoleDisplayName(SessionManager.CurrentUser.Role);
                imgProfilePhoto.Source = null;
                return;
            }

            txtProfileFullName.Text = string.IsNullOrWhiteSpace(profile.FullName)
                ? "Данные сотрудника не привязаны"
                : profile.FullName;
            txtProfilePosition.Text = string.IsNullOrWhiteSpace(profile.Position)
                ? "Должность не указана"
                : profile.Position;
            txtProfileLogin.Text = "Логин: " + profile.Login;
            txtProfileRole.Text = "Роль: " + GetRoleDisplayName(profile.Role);
            imgProfilePhoto.Source = ConvertBytesToImage(profile.PhotoBytes);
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

        private BitmapImage ConvertBytesToImage(byte[] photoBytes)
        {
            if (photoBytes == null || photoBytes.Length == 0)
            {
                return null;
            }

            BitmapImage bitmapImage = new BitmapImage();
            using (MemoryStream memoryStream = new MemoryStream(photoBytes))
            {
                bitmapImage.BeginInit();
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.StreamSource = memoryStream;
                bitmapImage.EndInit();
            }

            return bitmapImage;
        }

        private string GetCurrentNewPassword()
        {
            return isNewPasswordVisible ? txtNewPasswordVisible.Text : txtNewPassword.Password;
        }

        private string GetCurrentConfirmPassword()
        {
            return isConfirmPasswordVisible ? txtConfirmPasswordVisible.Text : txtConfirmPassword.Password;
        }

        private void ToggleNewPassword_Click(object sender, RoutedEventArgs e)
        {
            if (isNewPasswordVisible)
            {
                txtNewPassword.Password = txtNewPasswordVisible.Text;
                txtNewPasswordVisible.Visibility = Visibility.Collapsed;
                txtNewPassword.Visibility = Visibility.Visible;
                isNewPasswordVisible = false;
            }
            else
            {
                txtNewPasswordVisible.Text = txtNewPassword.Password;
                txtNewPasswordVisible.Visibility = Visibility.Visible;
                txtNewPassword.Visibility = Visibility.Collapsed;
                isNewPasswordVisible = true;
            }
        }

        private void ToggleConfirmPassword_Click(object sender, RoutedEventArgs e)
        {
            if (isConfirmPasswordVisible)
            {
                txtConfirmPassword.Password = txtConfirmPasswordVisible.Text;
                txtConfirmPasswordVisible.Visibility = Visibility.Collapsed;
                txtConfirmPassword.Visibility = Visibility.Visible;
                isConfirmPasswordVisible = false;
            }
            else
            {
                txtConfirmPasswordVisible.Text = txtConfirmPassword.Password;
                txtConfirmPasswordVisible.Visibility = Visibility.Visible;
                txtConfirmPassword.Visibility = Visibility.Collapsed;
                isConfirmPasswordVisible = true;
            }
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            if (SessionManager.CurrentUser == null)
            {
                MessageBox.Show("Текущий пользователь не определён.");
                return;
            }

            string newPassword = GetCurrentNewPassword().Trim();
            string confirmPassword = GetCurrentConfirmPassword().Trim();

            if (!DatabaseHelper.TryValidateStrongPassword(newPassword, out string validationMessage))
            {
                MessageBox.Show(validationMessage);
                return;
            }

            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            {
                MessageBox.Show("Подтверждение пароля не совпадает.");
                return;
            }

            DatabaseHelper.UpdateUserPassword(SessionManager.CurrentUser.Id, newPassword);

            txtNewPassword.Password = string.Empty;
            txtConfirmPassword.Password = string.Empty;
            txtNewPasswordVisible.Text = string.Empty;
            txtConfirmPasswordVisible.Text = string.Empty;

            MessageBox.Show("Пароль успешно изменён.");
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
