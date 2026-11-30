using System;
using System.Linq;
using System.Windows;
using StroyMagazin.Models;
using Microsoft.EntityFrameworkCore;

namespace StroyMagazin.Views
{
    public partial class OrderEditWindow : Window
    {
        private readonly Order? _editingOrder;
        private readonly User _currentUser;

        public OrderEditWindow(Order? order, User currentUser)
        {
            InitializeComponent();
            _editingOrder = order;
            _currentUser = currentUser;
            LoadComboBoxes();
            InitializeFormFields();
        }

        private void LoadComboBoxes()
        {
            try
            {
                using (var db = new Up02DbContext())
                {
                    ArtikulComboBox.ItemsSource = db.Products.ToList();
                    OrderStateComboBox.ItemsSource = db.OrderStates.ToList();
                    AddressComboBox.ItemsSource = db.Addresses.ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки справочников для заказа:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void InitializeFormFields()
        {
            if (_editingOrder == null)
            {
                this.Title = "Добавление нового заказа";
                WindowHeaderTextBlock.Text = "Добавление нового заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
                return;
            }

            this.Title = "Редактирование заказа";
            WindowHeaderTextBlock.Text = $"Редактирование заказа №{_editingOrder.Id}";

            OrderStateComboBox.SelectedValue = _editingOrder.OrderState;
            AddressComboBox.SelectedValue = _editingOrder.Adress;
            OrderDatePicker.SelectedDate = _editingOrder.OrderDate.ToDateTime(TimeOnly.MinValue);
            DeliveryDatePicker.SelectedDate = _editingOrder.DeliveryDate.ToDateTime(TimeOnly.MinValue);

            var firstItem = _editingOrder.OrderItems.FirstOrDefault();
            if (firstItem != null)
            {
                ArtikulComboBox.SelectedValue = firstItem.ProductId;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ArtikulComboBox.SelectedValue == null ||
                OrderStateComboBox.SelectedValue == null ||
                AddressComboBox.SelectedValue == null ||
                OrderDatePicker.SelectedDate == null ||
                DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Пожалуйста, заполните все поля: артикул, статус заказа, адрес пункта выдачи, дату заказа и дату выдачи.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show(
                    "Дата выдачи не может быть раньше даты оформления заказа.",
                    "Ошибка дат",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string selectedArtikul = (string)ArtikulComboBox.SelectedValue;

            try
            {
                using (var db = new Up02DbContext())
                {
                    Order orderEntity;

                    if (_editingOrder == null)
                    {
                        orderEntity = new Order();
                        orderEntity.UserId = _currentUser.Id;
                        orderEntity.CodeForObtaining = new Random().Next(100, 999);
                        db.Orders.Add(orderEntity);
                    }
                    else
                    {
                        orderEntity = db.Orders
                            .Include(o => o.OrderItems)
                            .First(o => o.Id == _editingOrder.Id);
                    }

                    orderEntity.OrderState = (long)OrderStateComboBox.SelectedValue;
                    orderEntity.Adress = (long)AddressComboBox.SelectedValue;
                    orderEntity.OrderDate = DateOnly.FromDateTime(OrderDatePicker.SelectedDate.Value);
                    orderEntity.DeliveryDate = DateOnly.FromDateTime(DeliveryDatePicker.SelectedDate.Value);

                    db.SaveChanges();

                    // Обновляем привязку артикула в таблице order_items
                    if (_editingOrder != null && orderEntity.OrderItems.Any())
                    {
                        db.OrderItems.RemoveRange(orderEntity.OrderItems);
                        db.SaveChanges();
                    }

                    OrderItem newOrderItem = new OrderItem
                    {
                        OrderId = orderEntity.Id,
                        ProductId = selectedArtikul,
                        Quantity = 1
                    };
                    db.OrderItems.Add(newOrderItem);
                    db.SaveChanges();
                }

                MessageBox.Show("Данные заказа успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при сохранении заказа:\n{ex.Message}",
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