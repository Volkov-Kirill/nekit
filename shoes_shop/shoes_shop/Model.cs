using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace shoes_shop
{
    public class UserInfo
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
    }

    public class ProductItem
    {
        public int ProductId { get; set; }
        public string CategoryName { get; set; }
        public string ManufacturerName { get; set; }
        public string ProductName { get; set; }
        public string Composition { get; set; }
        public string Description { get; set; }
        public string SizeRange { get; set; }
        public string ImageName { get; set; }
        public decimal BasePrice { get; set; }
        public int TotalStock { get; set; }
        public bool HasOrdersInPrevMonth { get; set; }

        public string ImagePath
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ImageName))
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", ImageName);
                    if (File.Exists(path))
                        return path;
                }
                return "pack://application:,,,/Resources/picture.png";
            }
        }

        public string HeaderTitle => $"{ManufacturerName} | {ProductName}";
        public string StockStatusText => TotalStock > 5 ? "много" : "мало";
        public string CardBackground => TotalStock <= 3 ? "#FF8080" : "#FFFFFF";
        public decimal FinalPrice => HasOrdersInPrevMonth ? BasePrice : Math.Round(BasePrice * 0.75m, 2);
        public string PriceText => $"{FinalPrice:N2} руб.";
    }

    public class CartItem
    {
        public int StockItemId { get; set; }
        public string ProductName { get; set; }
        public decimal SizeValue { get; set; }
        public int Quantity { get; set; }
        public int MaxAvailable { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => Quantity * UnitPrice;
    }

    public static class AppSession
    {
        public static UserInfo CurrentUser { get; set; }
        public static List<CartItem> Cart { get; set; } = new List<CartItem>();
    }
}
