using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.SqlClient;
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

namespace lab_12
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<Product> _products;
        private ProductRepository repository;
        private ObservableCollection<Order> _orders;
        private OrderRepository orderRepository;
        private const string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=ShopDB;Integrated Security=true;Encrypt=False";
        private ObservableCollection<OrderItem> orderItems = new ObservableCollection<OrderItem>();

        public MainWindow()
        {
            InitializeComponent();
            _products = new ObservableCollection<Product>();
            productDG.ItemsSource = _products;
            repository = new ProductRepository(connectionString);
            LoadProducts();
            LoadCategories();
            _orders = new ObservableCollection<Order>();
            dgOrders.ItemsSource = _orders;
            orderRepository = new OrderRepository();
            LoadOrders();
            LoadCurrentUser();
            dgOrderItems.ItemsSource = orderItems;
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            LoadOrders();
        }
        public void LoadProducts()
        {
            try
            {

                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open(); // открыть соединение
                    string sql = @"SELECT p.Id, p.Name, p.Price, p.Quantity, c.Name AS Category
                                   FROM Products p
                                    LEFT JOIN Categories c ON p.CategoryId = c.Id
                                    ORDER BY p.Name;";
                    _products.Clear();

                    using (var command = new SqlCommand(sql, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read()) // читаем строки по одной
                        {
                            _products.Add(new Product
                            {
                                id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Price = reader.GetDecimal(2),
                                Quantity = reader.GetInt32(3),
                                Category = reader.IsDBNull(4) ? "Без категории" : reader.GetString(4)
                            });
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Не удалось подключиться к серверу БД.\n" +
                    "Проверьте, что SQL Server запущен.",
                    "Ошибка подключения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            { UpdateStatusBar(); }
            productDG.ItemsSource = _products;
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new ProductEditWindow { Owner = this };

                if (dlg.ShowDialog() == true)
                {
                    // Проверяем категорию
                    if (string.IsNullOrWhiteSpace(dlg.Result.Category))
                    {
                        MessageBox.Show(
                            "Выберите категорию товара.",
                            "Не указана категория",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    repository.Add(dlg.Result);
                    LoadProducts();

                    MessageBox.Show(
                        "Товар успешно добавлен.",
                        "Готово",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (System.Data.SqlClient.SqlException)
            {
                MessageBox.Show(
                    "Не удалось сохранить товар. Проверьте введённые данные и наличие категории.",
                    "Ошибка сохранения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "При добавлении товара произошла непредвиденная ошибка.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void btnChange_Click(object sender, RoutedEventArgs e)
        {
            var select = productDG.SelectedItem as Product;

            if (select == null)
            {
                MessageBox.Show(
                    "Выберите товар для редактирования.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                var dlg = new ProductEditWindow(select) { Owner = this };

                if (dlg.ShowDialog() == true)
                {
                    repository.Update(dlg.Result);
                    LoadProducts();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка изменения товара:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var select = productDG.SelectedItem as Product;

            if (select == null)
            {
                MessageBox.Show(
                    "Выберите товар для удаления.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var answer = MessageBox.Show(
                "Удалить товар " + select.Name + "?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes)
            {
                try
                {
                    repository.Delete(select.id);
                    LoadProducts();
                }
                catch (SqlException ex)
                {
                    MessageBox.Show(
                        "Ошибка удаления товара:\n" + ex.Message,
                        "Ошибка базы данных",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string searchText = txtSearch.Text.Trim();

                if (searchText == "")
                {
                    LoadProducts();
                    return;
                }

                List<Product> results = repository.Search(searchText);

                _products.Clear();

                foreach (Product product in results)
                {
                    _products.Add(product);
                }

                UpdateStatusBar();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка поиска товаров:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Clear();
            LoadProducts();
        }

        private void LoadCategories()
        {
            cmbCategory.Items.Clear();

            cmbCategory.Items.Add("Все категории");

            List<string> categories = repository.GetCategories();

            foreach (string category in categories)
            {
                cmbCategory.Items.Add(category);
            }

            cmbCategory.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            decimal minPrice = 0;
            decimal maxPrice = 0;

            if (chkPrice.IsChecked == true)
            {
                if (!decimal.TryParse(txtPriceFrom.Text, out minPrice))
                {
                    MessageBox.Show("Введите корректную минимальную цену.",
                        "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtPriceFrom.Focus();
                    return;
                }

                if (!decimal.TryParse(txtPriceTo.Text, out maxPrice))
                {
                    MessageBox.Show("Введите корректную максимальную цену.",
                        "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtPriceTo.Focus();
                    return;
                }

                if (minPrice > maxPrice)
                {
                    MessageBox.Show(
                        "Минимальная цена не может быть больше максимальной.",
                        "Предупреждение",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    txtPriceFrom.Focus();
                    return;
                }
            }

            string search = txtSearch.Text.Trim();
            string category = cmbCategory.SelectedItem?.ToString();

            var view = CollectionViewSource.GetDefaultView(_products);

            view.Filter = item =>
            {
                Product product = item as Product;

                bool nameMatch = product.Name.IndexOf(
                    search, StringComparison.OrdinalIgnoreCase) >= 0;

                bool priceMatch = chkPrice.IsChecked != true ||
                    (product.Price >= minPrice && product.Price <= maxPrice);

                bool categoryMatch = category == "Все категории" ||
                    string.IsNullOrEmpty(category) ||
                    product.Category == category;

                return nameMatch && priceMatch && categoryMatch;
            };

            UpdateStatusBar();
        }

        private void btnApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void btnClearFilters_Click(object sender, RoutedEventArgs e)
        {
            chkPrice.IsChecked = false;
            txtPriceFrom.Clear();
            txtPriceTo.Clear();
            txtSearch.Clear();
            cmbCategory.SelectedIndex = 0;

            var view = CollectionViewSource.GetDefaultView(_products);
            view.Filter = null;
            view.Refresh();
        }

        private void cmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_products == null)
                return;
            var view = CollectionViewSource.GetDefaultView(_products);

            view.SortDescriptions.Clear();

            switch (cmbSort.SelectedIndex)
            {
                case 0:
                    view.SortDescriptions.Add(new SortDescription("Name", ListSortDirection.Ascending));
                    break;

                case 1:
                    view.SortDescriptions.Add(new SortDescription("Name", ListSortDirection.Descending));
                    break;

                case 2:
                    view.SortDescriptions.Add(new SortDescription("Price", ListSortDirection.Ascending));
                    break;

                case 3:
                    view.SortDescriptions.Add(new SortDescription("Price", ListSortDirection.Descending));
                    break;

                case 4:
                    view.SortDescriptions.Add(new SortDescription("Quantity", ListSortDirection.Ascending));
                    break;

                case 5:
                    view.SortDescriptions.Add(new SortDescription("Category", ListSortDirection.Ascending));
                    break;
            }
        }

        private void UpdateStatusBar()
        {
            var view = CollectionViewSource.GetDefaultView(_products);

            int visible = view.Cast<Product>().Count();
            int total = _products.Count;

            decimal sum = view.Cast<Product>()
                .Sum(p => p.Price * p.Quantity);

            txtCount.Text = $"Товаров: {visible} из {total}";
            txtTotal.Text = $"Итоговая сумма: {sum:N2} руб.";
        }

        private void LoadOrders()
        {
            try
            {
                _orders.Clear();

                List<Order> orders = orderRepository.GetAll();

                foreach (Order order in orders)
                {
                    _orders.Add(order);
                }
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заказов:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadCurrentUser()
        {
            try
            {
                using (System.Data.SqlClient.SqlConnection connection = new System.Data.SqlClient.SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT TOP 1 Id, Login, FullName, Role
                        FROM Users
                        WHERE IsActive = 1
                        ORDER BY Id";

                    using (System.Data.SqlClient.SqlCommand command = new System.Data.SqlClient.SqlCommand(query, connection))
                    using (System.Data.SqlClient.SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            Session.CurrentUser = new User
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Login = reader["Login"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                Role = reader["Role"].ToString()
                            };
                        }
                        else
                        { MessageBox.Show("В базе нет активных пользователей."); }
                    }
                }
            }
            catch (System.Data.SqlClient.SqlException ex)
            { MessageBox.Show("Ошибка загрузки пользователя: " + ex.Message); }
        }

        private void btnNewOrder_Click(object sender, RoutedEventArgs e)
        {
            NewOrderWindow window = new NewOrderWindow();
            window.Owner = this;

            if (window.ShowDialog() == true)
            {
                LoadProducts();
                LoadOrders();
            }
        }

        private void dgOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            orderItems.Clear();

            Order selectedOrder = dgOrders.SelectedItem as Order;

            if (selectedOrder == null) return;

            try
            {
                List<OrderItem> items = new OrderRepository().GetItems(selectedOrder.Id);

                foreach (OrderItem item in items)
                { orderItems.Add(item); }
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить состав заказа:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void btnChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            // проверка выбраного заказа
            Order selectedOrder = dgOrders.SelectedItem as Order;

            if (selectedOrder == null)
            {
                MessageBox.Show("Сначала выберите заказ.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // проверка выбранного статуса
            ComboBoxItem selectedItem = cmbOrderStatus.SelectedItem as ComboBoxItem;

            if (selectedItem == null)
            {
                MessageBox.Show("Выберите новый статус заказа.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            OrderStatus newStatus = (OrderStatus)Enum.Parse(
                typeof(OrderStatus),
                selectedItem.Tag.ToString());

            // проверка прав пользователя
            if (Session.CurrentUser == null ||
                (Session.CurrentUser.Role != "Manager" &&
                 Session.CurrentUser.Role != "Admin"))
            {
                MessageBox.Show("У вас нет прав на изменение статуса заказа.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // подтверждение изменений
            MessageBoxResult answer = MessageBox.Show(
                "Изменить статус заказа №" + selectedOrder.Id +
                " на «" + selectedItem.Content + "»?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                new OrderRepository().ChangeStatus(
                    selectedOrder.Id,
                    newStatus,
                    Session.CurrentUser.Role);

                MessageBox.Show("Статус заказа успешно изменён.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadOrders();
                LoadProducts();

                orderItems.Clear();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message,
                    "Изменение статуса",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show("Ошибка базы данных:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
