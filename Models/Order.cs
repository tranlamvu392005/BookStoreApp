namespace BookStoreApp.Models
{
    public enum OrderStatus { Pending, Confirmed, Shipped, Delivered, Cancelled }

    public class Order
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public string? ShippingAddress { get; set; }
        public ICollection<OrderDetail>? OrderDetails { get; set; }
    }
}