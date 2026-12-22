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
    /// Логика взаимодействия для OrdersPage.xaml
    /// </summary>
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e) => LoadOrders();

        private void LoadOrders()
        {
            try
            {
                string sql = @"
            SELECT o.order_id AS ""OrderId"", o.order_date AS ""OrderDate"", 
                   TRIM(u.last_name || ' ' || u.first_name || ' ' || COALESCE(u.middle_name, '')) AS ""ClientFio"",
                   COALESCE((SELECT SUM(quantity * unit_price) FROM order_items WHERE order_id = o.order_id), 0) AS ""TotalSum""
            FROM orders o
            JOIN users u ON o.user_id = u.user_id
            ORDER BY o.order_date DESC";
                OrdersGrid.ItemsSource = DbHelper.GetTable(sql).DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке заказов: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Details_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is DataRowView row)
            {
                try
                {
                    int orderId = Convert.ToInt32(row["OrderId"]);
                    string sql = @"
                SELECT p.product_name AS ""ProductName"", s.size_value AS ""SizeValue"", 
                       oi.quantity AS ""Quantity"", oi.unit_price AS ""UnitPrice""
                FROM order_items oi
                JOIN stock_items si ON oi.stock_item_id = si.stock_item_id
                JOIN products p ON si.product_id = p.product_id
                JOIN sizes s ON si.size_id = s.size_id
                WHERE oi.order_id = @oid";
                    DataTable dt = DbHelper.GetTable(sql, new NpgsqlParameter("@oid", orderId));

                    if (dt.Rows.Count == 0)
                    {
                        MessageBox.Show($"В заказе №{orderId} нет позиций.", "Детали заказа", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    string info = $"Состав заказа №{orderId}:\n\n";
                    foreach (DataRow r in dt.Rows)
                    {
                        decimal price = Convert.ToDecimal(r["UnitPrice"]);
                        info += $"• {r["ProductName"]} (разм. {r["SizeValue"]}) — {r["Quantity"]} шт. x {price:N2} руб.\n";
                    }

                    MessageBox.Show(info, "Детали заказа", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при получении состава заказа: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ в таблице для просмотра состава.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is DataRowView row)
            {
                int orderId = Convert.ToInt32(row["OrderId"]);
                var res = MessageBox.Show($"Вы действительно хотите безвозвратно удалить заказ №{orderId}?",
                                          "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (res == MessageBoxResult.Yes)
                {
                    try
                    {
                        DbHelper.Execute("DELETE FROM order_items WHERE order_id = @oid", new NpgsqlParameter("@oid", orderId));
                        DbHelper.Execute("DELETE FROM orders WHERE order_id = @oid", new NpgsqlParameter("@oid", orderId));
                        LoadOrders();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Не удалось удалить заказ: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ в таблице для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

    }
}
