using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using StroyMagazin.Models;
using Microsoft.EntityFrameworkCore;

namespace StroyMagazin.Views
{
    public partial class MainView : Window
    {
        private readonly User _currentUser;
        private List<Product> _allProducts = new List<Product>();
        private ICollectionView? _productsView;
        private bool _isEditWindowOpen = false;

        public MainView(User user)
        {
            InitializeComponent();
            _currentUser = user;
            ConfigureUserInterface();
            LoadProductsData();
        }

        private void ConfigureUserInterface()
        {
            if (_currentUser.Role == 0)
            {
                UserFioTextBlock.Text = "Гость";
                return;
            }

            UserFioTextBlock.Text = $"{_currentUser.SecondName} {_currentUser.FirstName} {_currentUser.LastName}".Trim();
            string roleName = _currentUser.RoleNavigation?.Name ?? string.Empty;

            if (roleName == "Менеджер" || roleName == "Администратор")
            {
                FilterPanel.Visibility = Visibility.Visible;
                BottomActionPanel.Visibility = Visibility.Visible;
            }

            if (roleName == "Администратор")
            {
                AdminButtonsPanel.Visibility = Visibility.Visible;
            }
        }

        public void LoadProductsData()
        {
            try
            {
                using (var db = new Up02DbContext())
                {
                    _allProducts = db.Products
                        .Include(p => p.CategoryNavigation)
                        .Include(p => p.ManufacturerNavigation)
                        .Include(p => p.SupplierNavigation)
                        .Include(p => p.UnitNavigation)
                        .Include(p => p.OrderItems)
                        .ToList();
                    var manufacturers = db.Publishers.OrderBy(p => p.Name).ToList();
                    manufacturers.Insert(0, new Publisher { Id = 0, Name = "Все производители" });
                    ManufacturerFilterComboBox.ItemsSource = manufacturers;
                    ManufacturerFilterComboBox.SelectedIndex = 0;
                }

                _productsView = CollectionViewSource.GetDefaultView(_allProducts);
                _productsView.Filter = FilterProducts;
                ProductsListBox.ItemsSource = _productsView;
                ApplyCurrentSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить список товаров из базы данных:\n{ex.Message}",
                    "Ошибка загрузки данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool FilterProducts(object obj)
        {
            if (obj is not Product product)
            {
                return false;
            }

            string search = SearchTextBox.Text.Trim().ToLower();
            bool matchesSearch = string.IsNullOrEmpty(search) ||
                (product.Artikul != null && product.Artikul.ToLower().Contains(search)) ||
                (product.Name != null && product.Name.ToLower().Contains(search)) ||
                (product.Description != null && product.Description.ToLower().Contains(search)) ||
                (product.CategoryNavigation?.Name != null && product.CategoryNavigation.Name.ToLower().Contains(search)) ||
                (product.ManufacturerNavigation?.Name != null && product.ManufacturerNavigation.Name.ToLower().Contains(search)) ||
                (product.SupplierNavigation?.Name != null && product.SupplierNavigation.Name.ToLower().Contains(search)) ||
                (product.UnitNavigation?.Name != null && product.UnitNavigation.Name.ToLower().Contains(search));

            bool matchesManufacturer = true;
            if (ManufacturerFilterComboBox.SelectedValue is long selectedManufacturerId && selectedManufacturerId != 0)
            {
                matchesManufacturer = product.Manufacturer == selectedManufacturerId;
            }

            return matchesSearch && matchesManufacturer;
        }

        private void ApplyCurrentSort()
        {
            if (_productsView == null)
            {
                return;
            }

            _productsView.SortDescriptions.Clear();

            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    _productsView.SortDescriptions.Add(new SortDescription("FinalPrice", ListSortDirection.Ascending));
                    break;
                case 2:
                    _productsView.SortDescriptions.Add(new SortDescription("FinalPrice", ListSortDirection.Descending));
                    break;
                case 3:
                    _productsView.SortDescriptions.Add(new SortDescription("AvaibleQuantity", ListSortDirection.Ascending));
                    break;
                case 4:
                    _productsView.SortDescriptions.Add(new SortDescription("AvaibleQuantity", ListSortDirection.Descending));
                    break;
                case 5:
                    _productsView.SortDescriptions.Add(new SortDescription("Sale", ListSortDirection.Ascending));
                    break;
                case 6:
                    _productsView.SortDescriptions.Add(new SortDescription("Sale", ListSortDirection.Descending));
                    break;
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        private void ManufacturerFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyCurrentSort();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AuthorizationView authWindow = new AuthorizationView();
            authWindow.Show();
            this.Close();
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditWindow(null);
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_currentUser.RoleNavigation?.Name != "Администратор")
            {
                return;
            }

            if (ProductsListBox.SelectedItem is Product selectedProduct)
            {
                OpenProductEditWindow(selectedProduct);
            }
        }

        private void OpenProductEditWindow(Product? product)
        {
            if (_isEditWindowOpen)
            {
                MessageBox.Show(
                    "Окно добавления или редактирования товара уже открыто.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _isEditWindowOpen = true;
            ProductEditWindow editWindow = new ProductEditWindow(product);
            editWindow.Owner = this;
            bool? result = editWindow.ShowDialog();
            _isEditWindowOpen = false;

            if (result == true)
            {
                LoadProductsData();
            }
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListBox.SelectedItem is not Product selectedProduct)
            {
                MessageBox.Show(
                    "Выберите товар из списка для удаления.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (selectedProduct.OrderItems.Any())
            {
                MessageBox.Show(
                    $"Невозможно удалить товар {selectedProduct.Name}, так как он присутствует в оформленных заказах.",
                    "Запрет удаления",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар {selectedProduct.Name}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (var db = new Up02DbContext())
                {
                    var productToDelete = db.Products.FirstOrDefault(p => p.Artikul == selectedProduct.Artikul);
                    if (productToDelete != null)
                    {
                        string? oldImage = productToDelete.Image;
                        db.Products.Remove(productToDelete);
                        db.SaveChanges();

                        if (!string.IsNullOrWhiteSpace(oldImage))
                        {
                            string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldImage);
                            if (File.Exists(imagePath))
                            {
                                File.Delete(imagePath);
                            }
                        }
                    }
                }

                MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadProductsData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при удалении товара:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWindow = new OrdersWindow(_currentUser);
            ordersWindow.Owner = this;
            ordersWindow.ShowDialog();
        }
    }
}
