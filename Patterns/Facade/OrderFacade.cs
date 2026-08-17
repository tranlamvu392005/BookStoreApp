using BookStoreApp.Patterns.Observer;
using BookStoreApp.Patterns.Singleton;

namespace BookStoreApp.Patterns.Facade
{
    /// <summary>
    /// FACADE PATTERN
    /// Mục đích: Cung cấp giao diện đơn giản cho một tập hợp các subsystem phức tạp.
    /// Ứng dụng: Gom toàn bộ quy trình đặt hàng (kiểm kho, tính giá, tạo đơn, thông báo)
    ///           vào 1 method PlaceOrder() duy nhất — Controller chỉ cần gọi 1 dòng.
    /// </summary>

    // Subsystem 1: Kiểm tra tồn kho
    public class InventoryService
    {
        public bool CheckStock(int bookId, int quantity)
        {
            Console.WriteLine($"[Inventory] Kiểm tra tồn kho BookId={bookId}, số lượng={quantity}");
            return true; // Demo luôn có hàng
        }

        public void DeductStock(int bookId, int quantity)
        {
            Console.WriteLine($"[Inventory] Trừ kho BookId={bookId}, số lượng={quantity}");
        }
    }

    // Subsystem 2: Xử lý thanh toán
    public class PaymentService
    {
        public bool ProcessPayment(string userId, decimal amount)
        {
            Console.WriteLine($"[Payment] Thanh toán {amount:N0}đ cho user {userId}");
            return true;
        }
    }

    // Subsystem 3: Tạo đơn hàng
    public class OrderCreationService
    {
        private static int _nextId = 1000;

        public int CreateOrder(string userId, decimal total)
        {
            var orderId = _nextId++;
            Console.WriteLine($"[Order] Tạo đơn #{orderId} cho user {userId}, tổng {total:N0}đ");
            return orderId;
        }
    }

    // FACADE — giao diện duy nhất che giấu mọi subsystem
    public class OrderFacade
    {
        private readonly InventoryService _inventory = new();
        private readonly PaymentService _payment = new();
        private readonly OrderCreationService _orderCreation = new();
        private readonly OrderEventManager _eventManager;

        public OrderFacade(OrderEventManager eventManager)
        {
            _eventManager = eventManager;
        }

        /// <summary>
        /// PlaceOrder: 1 method duy nhất thực hiện toàn bộ quy trình đặt hàng.
        /// Controller chỉ cần gọi method này, không cần biết chi tiết bên trong.
        /// </summary>
        public (bool Success, string Message, int OrderId) PlaceOrder(
            string userId, string userEmail,
            List<(int BookId, int Quantity)> items, decimal totalAmount)
        {
            // Bước 1: Kiểm tra tồn kho từng sản phẩm
            foreach (var (bookId, qty) in items)
            {
                if (!_inventory.CheckStock(bookId, qty))
                    return (false, $"Sách ID={bookId} không đủ hàng", 0);
            }

            // Bước 2: Tính phí ship qua Singleton
            var config = ShopConfiguration.Instance;
            var shipping = config.CalculateShipping(totalAmount);
            var finalAmount = totalAmount + shipping;

            // Bước 3: Xử lý thanh toán
            if (!_payment.ProcessPayment(userId, finalAmount))
                return (false, "Thanh toán thất bại", 0);

            // Bước 4: Tạo đơn hàng
            var orderId = _orderCreation.CreateOrder(userId, finalAmount);

            // Bước 5: Trừ kho
            foreach (var (bookId, qty) in items)
                _inventory.DeductStock(bookId, qty);

            // Bước 6: Kích hoạt Observer — thông báo tự động
            _eventManager.NotifyOrderPlaced(new OrderPlacedEvent
            {
                OrderId = orderId,
                UserId = userId,
                UserEmail = userEmail,
                TotalAmount = finalAmount
            });

            return (true, $"Đặt hàng thành công! Phí ship: {shipping:N0}đ", orderId);
        }
    }
}