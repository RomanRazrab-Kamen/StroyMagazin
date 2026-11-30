using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace StroyMagazin.Models
{
    public partial class Product
    {
        public string ImagePath
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Image))
                {
                    return "pack://application:,,,/Resources/Images/picture.png";
                }

                string diskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Image);
                if (File.Exists(diskPath))
                {
                    return diskPath;
                }

                return $"pack://application:,,,/Resources/Images/{Image}";
            }
        }

        public SolidColorBrush CardBackground
        {
            get
            {
                if (AvaibleQuantity == 0)
                {
                    return new SolidColorBrush(Colors.LightGray);
                }

                if (Sale.HasValue && Sale.Value > 25)
                {
                    return (SolidColorBrush)new BrushConverter().ConvertFrom("#23E1EF")!;
                }

                return new SolidColorBrush(Colors.White);
            }
        }

        public bool HasDiscount => Sale.HasValue && Sale.Value > 0;

        public Visibility OldPriceVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;

        public decimal FinalPrice
        {
            get
            {
                if (!HasDiscount)
                {
                    return Price;
                }

                decimal discountAmount = Price * Sale!.Value / 100m;
                return Math.Round(Price - discountAmount, 2);
            }
        }

        public string DiscountText => HasDiscount ? $"Скидка\n{Sale}%" : "Без скидки";
    }
}