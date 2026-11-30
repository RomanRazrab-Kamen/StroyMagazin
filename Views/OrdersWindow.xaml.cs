using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using StroyMagazin.Models;
using Microsoft.EntityFrameworkCore;

namespace StroyMagazin.Views
{
    public partial class OrdersWindow : Window
    {
        private readonly User _currentUser;
        private bool _isOrderEditOpen = false;

        public OrdersWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            ConfigureInterface();
            LoadOrdersData();
        }

        private void ConfigureInterface()
        {
            UserFioTextBlock.Text = $"{_currentUser.SecondName} {_currentUser.FirstName} {_currentUser.LastName}".Trim();

            if (_currentUser.RoleNavigation?.Name == "Администратор")
            {
                AdminOrderButtonsPanel.Visibility = Visibility.Visible;
            }
        }

        public void LoadOrdersData()
        {
            try
            {
                using (var db = new Up02DbContext())
                {
                    List<Order> orders = db.Orders
                        .Include(o => o.OrderStateNavigation)
                        .Include(o => o.AdressNavigation)
                        .Include(o => o.OrderItems)
                        .OrderByDescending(o => o.OrderDate)
                        .ToList();

                    OrdersListBox.ItemsSource = orders;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки списка заказов:\n{ex.Message}",
                    "Ошибка БД",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOrderEditWindow(null);
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_currentUser.RoleNavigation?.Name != "Администратор")
            {
                return;
            }

            if (OrdersListBox.SelectedItem is Order selectedOrder)
            {
                OpenOrderEditWindow(selectedOrder);
            }
        }

        private void OpenOrderEditWindow(Order? order)
        {
            if (_isOrderEditOpen)
            {
                MessageBox.Show(
                    "Окно добавления или редактирования заказа уже открыто.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _isOrderEditOpen = true;
            OrderEditWindow editWindow = new OrderEditWindow(order, _currentUser);
            editWindow.Owner = this;
            bool? result = editWindow.ShowDialog();
            _isOrderEditOpen = false;

            if (result == true)
            {
                LoadOrdersData();
            }
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListBox.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show(
                    "Выберите заказ из списка для удаления.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                $"Вы действительно хотите удалить заказ №{selectedOrder.Id} (артикул: {selectedOrder.DisplayArtikul})?",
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
                    var orderToDelete = db.Orders
                        .Include(o => o.OrderItems)
                        .FirstOrDefault(o => o.Id == selectedOrder.Id);

                    if (orderToDelete != null)
                    {
                        // Сначала удаляем связанные позиции заказа, чтобы не сработало ограничение внешнего ключа
                        db.OrderItems.RemoveRange(orderToDelete.OrderItems);
                        db.Orders.Remove(orderToDelete);
                        db.SaveChanges();
                    }
                }

                MessageBox.Show("Заказ успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadOrdersData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при удалении заказа:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}