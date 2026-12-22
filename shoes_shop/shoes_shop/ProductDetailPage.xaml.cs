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
    /// Логика взаимодействия для ProductDetailPage.xaml
    /// </summary>
    public partial class ProductDetailPage : Page
    {
        private ProductItem _product;

        private class SizeOption
        {
            public int StockItemId { get; set; }
            public decimal SizeValue { get; set; }
            public int AvailableQty { get; set; }
            public string DisplayText => $"{SizeValue} (в наличии: {AvailableQty})";
        }

        public ProductDetailPage(ProductItem product)
        {
            InitializeComponent();
            _product = product;

            if (!string.IsNullOrWhiteSpace(_product.ImagePath))
            {
                try
                {
                    ProductImg.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(_product.ImagePath, UriKind.RelativeOrAbsolute));
                }
                catch
                {
                }
            }

            TitleText.Text = _product.HeaderTitle;
            CategoryText.Text = $"Категория: {_product.CategoryName}";
            PriceText.Text = $"Цена: {_product.PriceText}";
            CompText.Text = $"Состав: {_product.Composition}";
            DescText.Text = $"Описание: {_product.Description}";
            RangeText.Text = $"Размерный ряд: {_product.SizeRange}";

            LoadSizes();
        }

        private void LoadSizes()
        {
            try
            {
                string sql = @"SELECT si.stock_item_id AS ""StockItemId"", s.size_value AS ""SizeValue"", si.quantity AS ""Quantity"" 
                           FROM stock_items si JOIN sizes s ON si.size_id = s.size_id 
                           WHERE si.product_id = @pid AND si.quantity > 0 ORDER BY s.size_value";
                DataTable dt = DbHelper.GetTable(sql, new NpgsqlParameter("@pid", _product.ProductId));

                var list = new List<SizeOption>();
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new SizeOption
                    {
                        StockItemId = Convert.ToInt32(r["StockItemId"]),
                        SizeValue = Convert.ToDecimal(r["SizeValue"]),
                        AvailableQty = Convert.ToInt32(r["Quantity"])
                    });
                }
                SizeCombo.ItemsSource = list;
                if (list.Count > 0)
                    SizeCombo.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки размеров: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void QtyBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = string.IsNullOrEmpty(e.Text) || !e.Text.All(char.IsDigit);
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppSession.CurrentUser == null)
            {
                MessageBox.Show("Для добавления товара в заказ необходимо авторизоваться.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(SizeCombo.SelectedItem is SizeOption selectedSize))
            {
                MessageBox.Show("Нет доступных размеров для заказа данного товара.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QtyBox.Text.Trim(), out int qty) || qty <= 0)
            {
                MessageBox.Show("Укажите корректное количество пар (целое число больше нуля).", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existing = AppSession.Cart.FirstOrDefault(c => c.StockItemId == selectedSize.StockItemId);
            int currentInCart = existing != null ? existing.Quantity : 0;

            if (currentInCart + qty > selectedSize.AvailableQty)
            {
                MessageBox.Show($"Недостаточно товара на складе. Доступно: {selectedSize.AvailableQty} шт.", "Превышение остатка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (existing != null)
                existing.Quantity += qty;
            else
                AppSession.Cart.Add(new CartItem
                {
                    StockItemId = selectedSize.StockItemId,
                    ProductName = _product.HeaderTitle,
                    SizeValue = selectedSize.SizeValue,
                    Quantity = qty,
                    MaxAvailable = selectedSize.AvailableQty,
                    UnitPrice = _product.FinalPrice
                });

            MessageBox.Show("Товар успешно добавлен в заказ!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            if (NavigationService != null && NavigationService.CanGoBack)
                NavigationService.GoBack();
        }
    }
}