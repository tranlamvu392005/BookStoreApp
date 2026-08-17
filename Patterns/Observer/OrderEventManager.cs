namespace BookStoreApp.Patterns.Observer
{
    /// <summary>
    /// OBSERVER PATTERN
    /// Mục đích: Khi subject (đối tượng quan sát) thay đổi trạng thái,
    ///           tất cả observers đăng ký sẽ được thông báo tự động.
    /// Ứng dụng: Khi đặt hàng thành công → tự động gửi email, cập nhật tồn kho, ghi log.
    /// </summary>

    // Observer interface — mọi handler phải implement
    public interface IOrderObserver
    {
        void OnOrderPlaced(OrderPlacedEvent orderEvent);
    }

    // Event data truyền cho observers
    public class OrderPlacedEvent
    {
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public DateTime PlacedAt { get; set; } = DateTime.Now;
    }

    // Subject (Observable) — quản lý danh sách observers
    public class OrderEventManager
    {
        private readonly List<IOrderObserver> _observers = new();

        // Đăng ký observer
        public void Subscribe(IOrderObserver observer) => _observers.Add(observer);

        // Hủy đăng ký observer
        public void Unsubscribe(IOrderObserver observer) => _observers.Remove(observer);

        // Thông báo cho tất cả observers khi có đơn hàng mới
        public void NotifyOrderPlaced(OrderPlacedEvent orderEvent)
        {
            foreach (var observer in _observers)
            {
                observer.OnOrderPlaced(orderEvent);
            }
        }
    }

    // Concrete Observer 1: Gửi email xác nhận đơn hàng
    public class EmailConfirmationObserver : IOrderObserver
    {
        public void OnOrderPlaced(OrderPlacedEvent e)
        {
            Console.WriteLine($"[OBSERVER - Email] Gửi xác nhận đơn #{e.OrderId} tới {e.UserEmail}, tổng {e.TotalAmount:N0}đ");
        }
    }

    // Concrete Observer 2: Cập nhật tồn kho
    public class InventoryObserver : IOrderObserver
    {
        public void OnOrderPlaced(OrderPlacedEvent e)
        {
            Console.WriteLine($"[OBSERVER - Kho] Cập nhật tồn kho cho đơn #{e.OrderId}");
        }
    }

    // Concrete Observer 3: Ghi log hoạt động
    public class OrderLogObserver : IOrderObserver
    {
        public void OnOrderPlaced(OrderPlacedEvent e)
        {
            Console.WriteLine($"[OBSERVER - Log] Đơn #{e.OrderId} đặt lúc {e.PlacedAt:dd/MM/yyyy HH:mm} bởi user {e.UserId}");
        }
    }
}