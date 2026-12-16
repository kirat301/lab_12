using lab_12;
using System;
using System.Collections.Generic;

namespace lab_12
{
    public enum OrderStatus
    {
        New = 0,
        Confirmed = 1,
        Completed = 2,
        Cancelled = 3
    }

    public class Order
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }

        public List<OrderItem> Items { get; private set; }

        public Order()
        {
            Items = new List<OrderItem>();
            OrderDate = DateTime.Now;
            Status = OrderStatus.New;
        }

        public decimal Total
        {
            get
            {
                decimal sum = 0;

                foreach (OrderItem item in Items)
                    sum += item.LineTotal;

                return sum;
            }
        }
    }
}