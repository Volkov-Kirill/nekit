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
    /// Логика взаимодействия для CatalogPage.xaml
    /// </summary>
    public partial class CatalogPage : Page
    {
        private List<ProductItem> _allProducts = new List<ProductItem>();

        public CatalogPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            bool isAuth = AppSession.CurrentUser != null;
            FilterPanel.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;
            CartButton.Visibility = isAuth ? Visibility.Visible : Visibility.Collapsed;

            string role = AppSession.CurrentUser?.RoleName?.Trim();
            bool canManageOrders = isAuth && (
                string.Equals(role, "Администратор", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "Менеджер", StringComparison.OrdinalIgnoreCase));

            OrdersButton.Visibility = canManageOrders ? Visibility.Visible : Visibility.Collapsed;

            LoadData();
        }

        private void LoadData()
        {
            try
            {
                DataTable dtCat = DbHelper.GetTable(@"SELECT category_name AS ""CategoryName"" FROM categories ORDER BY category_name");

                string previousCategory = CategoryCombo.SelectedItem?.ToString();

                List<string> cats = new List<string> { "Все категории" };
                foreach (DataRow row in dtCat.Rows)
                {
                    string catName = row["CategoryName"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(catName))
                        cats.Add(catName);
                }

                CategoryCombo.ItemsSource = cats;
                if (!string.IsNullOrEmpty(previousCategory) && cats.Contains(previousCategory))
                    CategoryCombo.SelectedItem = previousCategory;
                else
                    CategoryCombo.SelectedIndex = 0;

                string sql = @"
            SELECT 
                p.product_id AS ""ProductId"",
                c.category_name AS ""CategoryName"",
                m.manufacturer_name AS ""ManufacturerName"",
                p.product_name AS ""ProductName"",
                p.image_name AS ""ImageName"",
                p.composition AS ""Composition"",
                p.description AS ""Description"",
                p.size_range AS ""SizeRange"",
                p.price AS ""Price"",
                COALESCE((SELECT SUM(quantity)::int FROM stock_items WHERE product_id = p.product_id), 0) AS ""TotalStock"",
                CASE WHEN EXISTS (
                    SELECT 1 
                    FROM order_items oi 
                    JOIN orders o ON oi.order_id = o.order_id 
                    JOIN stock_items si ON oi.stock_item_id = si.stock_item_id 
                    WHERE si.product_id = p.product_id 
                      AND o.order_date >= date_trunc('month', CURRENT_DATE) - INTERVAL '1 month' 
                      AND o.order_date < date_trunc('month', CURRENT_DATE)
                ) THEN 1 ELSE 0 END AS ""HasPrevOrders""
            FROM products p
            JOIN subcategories sc ON p.subcategory_id = sc.subcategory_id
            JOIN categories c ON sc.category_id = c.category_id
            JOIN manufacturers m ON p.manufacturer_id = m.manufacturer_id";

                DataTable dtProd = DbHelper.GetTable(sql);
                _allProducts.Clear();

                foreach (DataRow r in dtProd.Rows)
                {
                    _allProducts.Add(new ProductItem
                    {
                        ProductId = Convert.ToInt32(r["ProductId"]),
                        CategoryName = r["CategoryName"]?.ToString() ?? string.Empty,
                        ManufacturerName = r["ManufacturerName"]?.ToString() ?? string.Empty,
                        ProductName = r["ProductName"]?.ToString() ?? string.Empty,
                        ImageName = r["ImageName"]?.ToString(),
                        Composition = r["Composition"]?.ToString() ?? string.Empty,
                        Description = r["Description"]?.ToString(),
                        SizeRange = r["SizeRange"]?.ToString(),
                        BasePrice = Convert.ToDecimal(r["Price"]),
                        TotalStock = Convert.ToInt32(r["TotalStock"]),
                        HasOrdersInPrevMonth = Convert.ToInt32(r["HasPrevOrders"]) == 1
                    });
                }

                if (SortCombo != null && SortCombo.SelectedIndex < 0)
                    SortCombo.SelectedIndex = 0;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке каталога: {ex.Message}", "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void Filter_Changed(object sender, EventArgs e) => ApplyFilters();

        private void ApplyFilters()
        {
            if (_allProducts == null || ProductsList == null)
                return;

            IEnumerable<ProductItem> query = _allProducts;

            string search = SearchBox?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    (p.ProductName != null && p.ProductName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (p.Description != null && p.Description.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            if (CategoryCombo != null && CategoryCombo.SelectedIndex > 0)
            {
                string selectedCategory = CategoryCombo.SelectedItem is ComboBoxItem item
                    ? item.Content?.ToString()
                    : CategoryCombo.SelectedItem?.ToString();

                if (!string.IsNullOrWhiteSpace(selectedCategory))
                {
                    query = query.Where(p => string.Equals(
                        p.CategoryName?.Trim(),
                        selectedCategory.Trim(),
                        StringComparison.OrdinalIgnoreCase));
                }
            }

            switch (SortCombo?.SelectedIndex)
            {
                case 1:
                    query = query.OrderBy(p => p.FinalPrice);
                    break;
                case 2:
                    query = query.OrderByDescending(p => p.FinalPrice);
                    break;
            }

            ProductsList.ItemsSource = query.ToList();
        }


        private void ProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (AppSession.CurrentUser == null)
            {
                MessageBox.Show("Для просмотра карточки товара и оформления заказа выполните вход в систему.", "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (ProductsList.SelectedItem is ProductItem item)
                NavigationService.Navigate(new ProductDetailPage(item));
        }

        private void CartButton_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new CartPage());
        private void OrdersButton_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new OrdersPage());
    }
}
