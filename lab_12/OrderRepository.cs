using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace lab_12
{
    public class OrderRepository
    {
        private readonly string connectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=ShopDB;Integrated Security=true;Encrypt=False";
        public List<Order> GetAll()
        {
            List<Order> orders = new List<Order>();
            Dictionary<int, Order> orderDictionary = new Dictionary<int, Order>();

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT
                    o.Id,
                    o.OrderDate,
                    o.Status,
                    o.UserId,
                    COALESCE(NULLIF(u.FullName, ''), u.Login) AS UserName,
                    oi.Id AS ItemId,
                    oi.ProductId,
                    p.Name AS ProductName,
                    oi.Quantity,
                    oi.UnitPrice
                    FROM Orders o
                    INNER JOIN Users u ON u.Id = o.UserId
                    LEFT JOIN OrderItems oi ON oi.OrderId = o.Id
                    LEFT JOIN Products p ON p.Id = oi.ProductId
                    ORDER BY o.OrderDate DESC, o.Id DESC, oi.Id";

                using (SqlCommand command = new SqlCommand(query, connection))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int orderId = Convert.ToInt32(reader["Id"]);

                        if (!orderDictionary.ContainsKey(orderId))
                        {
                            Order order = new Order();
                            order.Id = orderId;
                            order.OrderDate = Convert.ToDateTime(reader["OrderDate"]);
                            order.Status = (OrderStatus)Convert.ToInt32(reader["Status"]);
                            order.UserId = Convert.ToInt32(reader["UserId"]);
                            order.UserName = reader["UserName"].ToString();

                            orderDictionary.Add(orderId, order);
                            orders.Add(order);
                        }

                        if (reader["ItemId"] != DBNull.Value)
                        {
                            OrderItem item = new OrderItem();
    
                            item.Id = Convert.ToInt32(reader["ItemId"]);
                            item.OrderId = orderId;
                            item.ProductId = Convert.ToInt32(reader["ProductId"]);
                            item.ProductName = reader["ProductName"].ToString();
                            item.Quantity = Convert.ToInt32(reader["Quantity"]);
                            item.UnitPrice = Convert.ToDecimal(reader["UnitPrice"]);

                            orderDictionary[orderId].Items.Add(item);
                        }
                    }
                }
            }
            return orders;
        }

        public List<OrderItem> GetItems(int orderId)
        {
            List<OrderItem> items = new List<OrderItem>();

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                    SELECT
                    i.ProductId,
                    p.Name AS ProductName,
                    i.Quantity,
                    i.UnitPrice
                    FROM OrderItems i
                    INNER JOIN Products p ON p.Id = i.ProductId
                    WHERE i.OrderId = @OrderId";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            OrderItem item = new OrderItem();

                            item.ProductId = Convert.ToInt32(reader["ProductId"]);
                            item.ProductName = reader["ProductName"].ToString();
                            item.Quantity = Convert.ToInt32(reader["Quantity"]);
                            item.UnitPrice = Convert.ToDecimal(reader["UnitPrice"]);

                            items.Add(item);
                        }
                    }
                }
            }
            return items;
        }


        public int Create(List<CartItem> cart, int userId)
        {
            if (cart == null || cart.Count == 0) throw new InvalidOperationException("Нельзя оформить пустой заказ.");

            if (userId <= 0) throw new InvalidOperationException("Не выбран пользователь.");

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        decimal total = 0;
                        Dictionary<int, decimal> prices = new Dictionary<int, decimal>();

                        // наличие товаров и получаем цены
                        foreach (CartItem item in cart)
                        {
                            string priceQuery = @"
                                SELECT Price, Quantity
                                FROM Products WITH (UPDLOCK, ROWLOCK)
                                WHERE Id = @ProductId";

                            using (SqlCommand command = new SqlCommand(priceQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@ProductId", item.ProductId);

                                using (SqlDataReader reader = command.ExecuteReader())
                                {
                                    if (!reader.Read()) throw new InvalidOperationException("Товар не найден.");

                                    decimal price = Convert.ToDecimal(reader["Price"]);
                                    int stock = Convert.ToInt32(reader["Quantity"]);

                                    if (stock < item.Quantity) throw new InvalidOperationException("Недостаточно товара на складе: " + item.ProductName);

                                    prices[item.ProductId] = price;
                                    total += price * item.Quantity;
                                }
                            }
                        }

                        // создаём заказ
                        int orderId;

                        string orderQuery = @"
                            INSERT INTO Orders (OrderDate, Status, UserId, Total)
                            VALUES (GETDATE(), 0, @UserId, @Total);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        using (SqlCommand command = new SqlCommand(orderQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@UserId", userId);
                            command.Parameters.AddWithValue("@Total", total);

                            orderId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        // добавляем товары и уменьшаем остаток
                        foreach (CartItem item in cart)
                        {
                            string itemQuery = @"
                                INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)";

                            using (SqlCommand command = new SqlCommand(itemQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@OrderId", orderId);
                                command.Parameters.AddWithValue("@ProductId", item.ProductId);
                                command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                command.Parameters.AddWithValue("@UnitPrice", prices[item.ProductId]);

                                command.ExecuteNonQuery();
                            }

                            string updateQuery = @"
                                UPDATE Products
                                SET Quantity = Quantity - @Quantity
                                WHERE Id = @ProductId AND Quantity >= @Quantity";

                            using (SqlCommand command = new SqlCommand(updateQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                command.Parameters.AddWithValue("@ProductId", item.ProductId);

                                if (command.ExecuteNonQuery() == 0)
                                    throw new InvalidOperationException("Не удалось списать товар со склада: " + item.ProductName);
                            }
                        }

                        transaction.Commit();
                        return orderId;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static bool CanChangeStatus(OrderStatus from, OrderStatus to)
        {
            if (from == OrderStatus.New) return to == OrderStatus.Confirmed || to == OrderStatus.Cancelled;

            if (from == OrderStatus.Confirmed) return to == OrderStatus.Completed || to == OrderStatus.Cancelled;

            return false;
        }

        public void ChangeStatus(int orderId, OrderStatus newStatus, string role)
        {
            // проверка прав пользователя
            if (role != "Manager" && role != "Admin")
                throw new InvalidOperationException("У вас нет прав на изменение статуса заказа.");

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // получение текущего статуса заказа
                        OrderStatus currentStatus;

                        string selectQuery = @"
                            SELECT Status
                            FROM Orders WITH (UPDLOCK, HOLDLOCK)
                            WHERE Id = @OrderId";

                        using (SqlCommand command = new SqlCommand(selectQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@OrderId", orderId);

                            object result = command.ExecuteScalar();

                            if (result == null) throw new InvalidOperationException("Заказ не найден.");

                            currentStatus = (OrderStatus)Convert.ToInt32(result);
                        }

                        // проверка допустимости перехода
                        if (!CanChangeStatus(currentStatus, newStatus)) throw new InvalidOperationException("Этот статус сменить нельзя.");

                        // отмена заказа
                        if (newStatus == OrderStatus.Cancelled)
                        {
                            string itemsQuery = @"
                                SELECT ProductId, Quantity
                                FROM OrderItems
                                WHERE OrderId = @OrderId";

                            using (SqlCommand command = new SqlCommand(itemsQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@OrderId", orderId);

                                using (SqlDataReader reader = command.ExecuteReader())
                                {
                                    List<OrderItem> items = new List<OrderItem>();

                                    while (reader.Read())
                                    {
                                        OrderItem item = new OrderItem();
                                        item.ProductId = Convert.ToInt32(reader["ProductId"]);
                                        item.Quantity = Convert.ToInt32(reader["Quantity"]);
                                        items.Add(item);
                                    }

                                    reader.Close();

                                    foreach (OrderItem item in items)
                                    {
                                        string updateProductQuery = @"
                                            UPDATE Products
                                            SET Quantity = Quantity + @Quantity
                                            WHERE Id = @ProductId";

                                        using (SqlCommand updateCommand =new SqlCommand(updateProductQuery, connection, transaction))
                                        {
                                            updateCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                                            updateCommand.Parameters.AddWithValue("@ProductId", item.ProductId);

                                            if (updateCommand.ExecuteNonQuery() == 0)throw new InvalidOperationException("Не удалось вернуть товар на склад.");
                                        }
                                    }
                                }
                            }
                        }

                        // обнавление статуса заказа
                        string updateOrderQuery = @"
                            UPDATE Orders
                            SET Status = @Status
                            WHERE Id = @OrderId";

                        using (SqlCommand command = new SqlCommand(updateOrderQuery, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@Status", (int)newStatus);
                            command.Parameters.AddWithValue("@OrderId", orderId);

                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
