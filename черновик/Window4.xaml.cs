using Microsoft.Win32;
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
using System.IO;

namespace черновик
{
    /// <summary>
    /// Логика взаимодействия для Window4.xaml
    /// </summary>
    public partial class Window4 : Window
    {
        private byte[] selectedPhotoBytes;
        private bool isEmployeePasswordVisible;

        public Window4()
        {
            InitializeComponent();
        }
       

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите фото";
            dialog.Filter = "Изображения|*.jpg;*.jpeg;*.png";

            if (dialog.ShowDialog() == true)
            {
                selectedPhotoBytes = File.ReadAllBytes(dialog.FileName);

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(dialog.FileName);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                PhotoPreview.Source = bitmap;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                string.IsNullOrWhiteSpace(PositionBox.Text) ||
                string.IsNullOrWhiteSpace(EmailBox.Text) ||
                string.IsNullOrWhiteSpace(LoginBox.Text) ||
                string.IsNullOrWhiteSpace(GetCurrentEmployeePassword()))
            {
                MessageBox.Show("Заполните обязательные поля.");
                return;
            }

            if (selectedPhotoBytes == null || selectedPhotoBytes.Length == 0)
            {
                MessageBox.Show("Добавьте фотографию сотрудника.");
                return;
            }

            string email = EmailBox.Text.Trim();
            string login = LoginBox.Text.Trim();
            string password = GetCurrentEmployeePassword().Trim();

            if (login.Length < 3)
            {
                MessageBox.Show("Логин должен содержать минимум 3 символа.");
                return;
            }

            if (!DatabaseHelper.TryValidateStrongPassword(password, out string passwordValidationMessage))
            {
                MessageBox.Show(passwordValidationMessage);
                return;
            }

            if (DatabaseHelper.EmployeeEmailExists(email))
            {
                MessageBox.Show("Сотрудник с таким email уже существует.");
                return;
            }

            if (DatabaseHelper.UserLoginExists(login))
            {
                MessageBox.Show("Такой логин уже занят. Укажите другой логин.");
                return;
            }

            try
            {
                DatabaseHelper.AddEmployeeWithUser(
                    selectedPhotoBytes,
                    NameBox.Text.Trim(),
                    PositionBox.Text.Trim(),
                    email,
                    login,
                    password);
            }
            catch (Exception)
            {
                MessageBox.Show("Не удалось сохранить сотрудника и учётную запись. Попробуйте ещё раз.");
                return;
            }

            MessageBox.Show("Сотрудник и учётная запись успешно добавлены.");
            DialogResult = true;
            Close();
        }

        private string GetCurrentEmployeePassword()
        {
            return isEmployeePasswordVisible ? EmployeePasswordVisibleBox.Text : EmployeePasswordBox.Password;
        }

        private void ToggleEmployeePassword_Click(object sender, RoutedEventArgs e)
        {
            if (isEmployeePasswordVisible)
            {
                EmployeePasswordBox.Password = EmployeePasswordVisibleBox.Text;
                EmployeePasswordVisibleBox.Visibility = Visibility.Collapsed;
                EmployeePasswordBox.Visibility = Visibility.Visible;
                isEmployeePasswordVisible = false;
            }
            else
            {
                EmployeePasswordVisibleBox.Text = EmployeePasswordBox.Password;
                EmployeePasswordVisibleBox.Visibility = Visibility.Visible;
                EmployeePasswordBox.Visibility = Visibility.Collapsed;
                isEmployeePasswordVisible = true;
            }
        }
    }
}
