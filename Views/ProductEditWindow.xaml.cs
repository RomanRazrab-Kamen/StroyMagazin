using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using StroyMagazin.Models;
using Microsoft.Win32;

namespace StroyMagazin.Views
{
    public partial class ProductEditWindow : Window
    {
        private readonly Product? _editingProduct;
        private string? _selectedNewImageSourcePath;

        public ProductEditWindow(Product? product)
        {
            InitializeComponent();
            _editingProduct = product;
            LoadComboBoxes();
            InitializeFormFields();
        }

        private void LoadComboBoxes()
        {
            try
            {
                using (var db = new Up02DbContext())
                {
                    CategoryComboBox.ItemsSource = db.Categories.ToList();
                    ManufacturerComboBox.ItemsSource = db.Publishers.ToList();
                    UnitComboBox.ItemsSource = db.Units.ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки справочников из БД:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void InitializeFormFields()
        {
            if (_editingProduct == null)
            {
                this.Title = "Добавление нового товара";
                WindowHeaderTextBlock.Text = "Добавление нового товара";
                ArtikulPanel.Visibility = Visibility.Collapsed;
                return;
            }

            this.Title = "Редактирование товара";
            WindowHeaderTextBlock.Text = "Редактирование товара";
            ArtikulPanel.Visibility = Visibility.Visible;

            ArtikulTextBox.Text = _editingProduct.Artikul;
            NameTextBox.Text = _editingProduct.Name;
            DescriptionTextBox.Text = _editingProduct.Description;
            PriceTextBox.Text = _editingProduct.Price.ToString("F2", CultureInfo.InvariantCulture);
            QuantityTextBox.Text = _editingProduct.AvaibleQuantity.ToString();
            SaleTextBox.Text = (_editingProduct.Sale ?? 0).ToString();

            CategoryComboBox.SelectedValue = _editingProduct.Category;
            ManufacturerComboBox.SelectedValue = _editingProduct.Manufacturer;
            SupplierTextBox.Text = _editingProduct.SupplierNavigation?.Name ?? string.Empty;
            UnitComboBox.SelectedValue = _editingProduct.Unit;

            LoadPreviewImage(_editingProduct.ImagePath);
        }

        private void LoadPreviewImage(string path)
        {
            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.RelativeOrAbsolute);
                bitmap.EndInit();
                ProductImagePreview.Source = bitmap;
            }
            catch
            {
                ProductImagePreview.Source = new BitmapImage(new Uri("/Resources/Images/picture.png", UriKind.Relative));
            }
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Выберите изображение товара";
            openFileDialog.Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg";

            if (openFileDialog.ShowDialog() == true)
            {
                _selectedNewImageSourcePath = openFileDialog.FileName;
                LoadPreviewImage(_selectedNewImageSourcePath);
            }
        }

        private string SaveResizedImage(string sourceFilePath)
        {
            string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            if (!Directory.Exists(imagesFolder))
            {
                Directory.CreateDirectory(imagesFolder);
            }

            string newFileName = $"{Guid.NewGuid()}.jpg";
            string destinationPath = Path.Combine(imagesFolder, newFileName);

            BitmapImage original = new BitmapImage();
            original.BeginInit();
            original.CacheOption = BitmapCacheOption.OnLoad;
            original.UriSource = new Uri(sourceFilePath, UriKind.Absolute);
            original.EndInit();

            double scaleX = 300.0 / original.PixelWidth;
            double scaleY = 200.0 / original.PixelHeight;
            TransformedBitmap resizedBitmap = new TransformedBitmap(original, new ScaleTransform(scaleX, scaleY));

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.QualityLevel = 90;
            encoder.Frames.Add(BitmapFrame.Create(resizedBitmap));

            using (FileStream fileStream = new FileStream(destinationPath, FileMode.Create))
            {
                encoder.Save(fileStream);
            }

            return newFileName;
        }

        private void DeleteOldImageFile(string? oldFileName)
        {
            if (string.IsNullOrWhiteSpace(oldFileName))
            {
                return;
            }

            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldFileName);
            if (File.Exists(fullPath))
            {
                try
                {
                    File.Delete(fullPath);
                }
                catch
                {
                }
            }
        }

        private string GenerateNextArtikul(Up02DbContext db)
        {
            var allArtikuls = db.Products.Select(p => p.Artikul).ToList();
            long maxNumber = 0;

            foreach (string art in allArtikuls)
            {
                string digitsOnly = new string(art.Where(char.IsDigit).ToArray());
                if (long.TryParse(digitsOnly, out long num) && num > maxNumber)
                {
                    maxNumber = num;
                }
            }

            return (maxNumber + 1).ToString();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text) ||
                CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                string.IsNullOrWhiteSpace(SupplierTextBox.Text) ||
                UnitComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Заполните наименование товара и выберите значения во всех выпадающих списках (Категория, Производитель, Поставщик, Ед. измерения).",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string priceRaw = PriceTextBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show(
                    "Некорректная цена.\nВведите положительное число (допускаются копейки, например: 450.50).",
                    "Ошибка ввода цены",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out int quantity) || quantity < 0)
            {
                MessageBox.Show(
                    "Некорректное количество на складе.\nВведите целое неотрицательное число (0 или больше).",
                    "Ошибка ввода количества",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(SaleTextBox.Text.Trim(), out int sale) || sale < 0 || sale > 100)
            {
                MessageBox.Show(
                    "Некорректный размер скидки.\nВведите целое число от 0 до 100.",
                    "Ошибка ввода скидки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new Up02DbContext())
                {
                    Product productEntity;

                    if (_editingProduct == null)
                    {
                        productEntity = new Product();
                        productEntity.Artikul = GenerateNextArtikul(db);
                        // НЕ вызывайте db.Products.Add(productEntity) здесь!
                    }
                    else
                    {
                        productEntity = db.Products.First(p => p.Artikul == _editingProduct.Artikul);
                    }

                    productEntity.Name = NameTextBox.Text.Trim();
                    productEntity.Description = DescriptionTextBox.Text.Trim();
                    productEntity.Category = (long)CategoryComboBox.SelectedValue;
                    productEntity.Manufacturer = (long)ManufacturerComboBox.SelectedValue;
                    productEntity.Unit = (long)UnitComboBox.SelectedValue;
                    productEntity.Price = Math.Round(price, 2);
                    productEntity.AvaibleQuantity = quantity;
                    productEntity.Sale = sale;

                    // Сначала сохраняем нового поставщика (если его нет в БД)
                    string supplierName = SupplierTextBox.Text.Trim();
                    var supplierEntity = db.Authors.FirstOrDefault(a => a.Name.ToLower() == supplierName.ToLower());
                    if (supplierEntity == null)
                    {
                        supplierEntity = new Author { Name = supplierName };
                        db.Authors.Add(supplierEntity);
                        db.SaveChanges();
                    }
                    productEntity.Supplier = supplierEntity.Id;

                    if (!string.IsNullOrEmpty(_selectedNewImageSourcePath))
                    {
                        string? oldImage = productEntity.Image;
                        string savedImageName = SaveResizedImage(_selectedNewImageSourcePath);
                        productEntity.Image = savedImageName;
                        if (_editingProduct != null)
                        {
                            DeleteOldImageFile(oldImage);
                        }
                    }

                    // Добавляем новый товар в контекст ТОЛЬКО СЕЙЧАС, когда все поля заполнены
                    if (_editingProduct == null)
                    {
                        db.Products.Add(productEntity);
                    }

                    db.SaveChanges();
                }
            
                MessageBox.Show("Данные товара успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                string errorDetails = ex.InnerException?.Message ?? ex.Message;
                MessageBox.Show(
                    $"Ошибка при сохранении товара в базу данных:\n{errorDetails}",
                    "Ошибка БД",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}