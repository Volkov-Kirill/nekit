using Npgsql;
using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace shoes_shop
{
    /// <summary>
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин из списка пользователей системы.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string sql = @"SELECT u.user_id AS ""UserId"", u.last_name AS ""LastName"", 
                              u.first_name AS ""FirstName"", u.middle_name AS ""MiddleName"", 
                              r.role_name AS ""RoleName"" 
                       FROM users u JOIN roles r ON u.role_id = r.role_id 
                       WHERE u.login = @login";

                DataTable dt = DbHelper.GetTable(sql, new NpgsqlParameter("@login", login));
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Пользователь с указанным логином не найден. Проверьте правильность ввода.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                DataRow row = dt.Rows[0];
                string fullName = string.Join(" ", new[]
                {
            row["LastName"]?.ToString(),
            row["FirstName"]?.ToString(),
            row["MiddleName"]?.ToString()
        }.Where(s => !string.IsNullOrWhiteSpace(s)));

                AppSession.CurrentUser = new UserInfo
                {
                    UserId = Convert.ToInt32(row["UserId"]),
                    FullName = fullName,
                    RoleName = row["RoleName"]?.ToString() ?? string.Empty
                };
                AppSession.Cart.Clear();

                NavigationService?.Navigate(new CatalogPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к базе данных: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            AppSession.Cart.Clear();
            NavigationService?.Navigate(new CatalogPage());
        }

    }
}
