using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Windows.Shapes;

namespace lab_12
{
    public partial class NewOrderWindow : Window
    {
        private ObservableCollection<Product> products;
        private ObservableCollection<CartItem> cart;
        private ProductRepository productRepository;
        private const string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=ShopDB;Integrated Security=true;Encrypt=False";
        public NewOrderWindow()
        {
            InitializeComponent();
            products = new ObservableCollection<Product>();
            cart = new ObservableCollection<CartItem>();
            
            productRepository = new ProductRepository(connectionString);
            dgCatalog.ItemsSource = products;
            dgCart.ItemsSource = cart;

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                products.Clear();

                foreach (Product product in productRepository.GetAll()) products.Add(product);
            }
            catch (System.Data.SqlClient.SqlException ex)
            { MessageBox.Show("Ошибка загрузки товаров:\n" + ex.Message); }
        }

        private void btnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            Product selectedProduct = dgCatalog.SelectedItem as Product;

            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар из каталога.");
                return;
            }

            int quantity;

            if (!int.TryParse(txtQuantity.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите целое количество больше нуля.");
                return;
            }

            CartItem existingItem = cart.FirstOrDefault(x => x.ProductId == selectedProduct.id);

            int alreadyAdded = existingItem == null ? 0 : existingItem.Quantity;
            int available = selectedProduct.Quantity - alreadyAdded;

            if (quantity > available)
            {
                MessageBox.Show("Недостаточно товара на складе. Доступно для добавления: " + available);
                return;
            }

            if (existingItem == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = selectedProduct.id,
                    ProductName = selectedProduct.Name,
                    UnitPrice = selectedProduct.Price,
                    AvailableQuantity = selectedProduct.Quantity,
                    Quantity = quantity
                });
            }
            else
            { existingItem.Quantity += quantity; }

            UpdateTotal();
        }

        private void btnRemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            CartItem selectedItem = dgCart.SelectedItem as CartItem;

            if (selectedItem == null)
            {
                MessageBox.Show("Выберите позицию в заказе.");
                return;
            }

            cart.Remove(selectedItem);
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal total = cart.Sum(x => x.Total);

            txtTotal.Text = $"Итого: {total:N2} руб.";
            btnCheckout.IsEnabled = cart.Count > 0;
        }

        private void btnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста.");
                return;
            }

            if (Session.CurrentUser == null)
            {
                MessageBox.Show("Не удалось определить текущего пользователя.");
                return;
            }

            try
            {
                int orderId = new OrderRepository().Create(cart.ToList(),Session.CurrentUser.Id);

                MessageBox.Show(
                    "Заказ " + orderId + " успешно оформлен!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                DialogResult = true;
                Close();
            }
            catch (InvalidOperationException ex)
            { MessageBox.Show(ex.Message, "Не удалось оформить заказ"); }
            
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка базы данных:\n" + ex.Message,
                    "Ошибка");
            }
        }
    }
}
