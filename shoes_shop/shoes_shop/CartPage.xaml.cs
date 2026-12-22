using Npgsql;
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

namespace shoes_shop
{
    /// <summary>
    /// Логика взаимодействия для CartPage.xaml
    /// </summary>
    public partial class CartPage : Page
    {
        public CartPage()
        {
            InitializeComponent();
            RefreshCart();
        }

        private void RefreshCart()
        {
            CartGrid.ItemsSource = null;
            CartGrid.ItemsSource = AppSession.Cart;
            decimal total = AppSession.Cart.Sum(i => i.TotalPrice);
            TotalSumText.Text = $"Итого: {total:N2} руб.";
        }

        private void Plus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is CartItem item)
            {
                if (item.Quantity + 1 > item.MaxAvailable)
                {
                    MessageBox.Show($"Больше нет в наличии (максимум {item.MaxAvailable} шт.).", "Ограничение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                item.Quantity++;
                RefreshCart();
            }
        }

        private void Minus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is CartItem item)
            {
                if (item.Quantity > 1)
                    item.Quantity--;
                else
                    AppSession.Cart.Remove(item);
                RefreshCart();
            }
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is CartItem item)
            {
                AppSession.Cart.Remove(item);
                RefreshCart();
            }
        }

        private void ConfirmOrder_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.CurrentUser == null)
            {
                MessageBox.Show("Для оформления заказа необходимо войти в аккаунт.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AppSession.Cart.Count == 0)
            {
                MessageBox.Show("Заказ пуст. Добавьте товары из каталога перед оформлением.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (NpgsqlConnection conn = new NpgsqlConnection(DbHelper.ConnectionString))
            {
                conn.Open();
                using (NpgsqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        string sqlOrder = "INSERT INTO orders (user_id, order_date) VALUES (@uid, CURRENT_TIMESTAMP) RETURNING order_id";
                        int orderId;
                        using (NpgsqlCommand cmd = new NpgsqlCommand(sqlOrder, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@uid", AppSession.CurrentUser.UserId);
                            orderId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        foreach (var item in AppSession.Cart)
                        {
                            string sqlStock = "UPDATE stock_items SET quantity = quantity - @qty WHERE stock_item_id = @sid AND quantity >= @qty";
                            using (NpgsqlCommand cmd = new NpgsqlCommand(sqlStock, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@qty", item.Quantity);
                                cmd.Parameters.AddWithValue("@sid", item.StockItemId);
                                int updated = cmd.ExecuteNonQuery();
                                if (updated == 0)
                                    throw new Exception($"Товара «{item.ProductName}» (размер {item.SizeValue}) недостаточно на складе.");
                            }

                            string sqlItem = "INSERT INTO order_items (order_id, stock_item_id, quantity, unit_price) VALUES (@oid, @sid, @qty, @price)";
                            using (NpgsqlCommand cmd = new NpgsqlCommand(sqlItem, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@oid", orderId);
                                cmd.Parameters.AddWithValue("@sid", item.StockItemId);
                                cmd.Parameters.AddWithValue("@qty", item.Quantity);
                                cmd.Parameters.AddWithValue("@price", item.UnitPrice);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        AppSession.Cart.Clear();
                        MessageBox.Show($"Заказ №{orderId} успешно оформлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        NavigationService.Navigate(new CatalogPage());
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        MessageBox.Show($"Не удалось сохранить заказ: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

    }
}
