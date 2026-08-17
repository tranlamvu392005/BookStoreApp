namespace BookStoreApp.Patterns.Singleton
{
    /// <summary>
    /// SINGLETON PATTERN
    /// Mục đích: Đảm bảo class chỉ có DUY NHẤT 1 instance trong toàn bộ ứng dụng.
    /// Ứng dụng: Lưu cấu hình của cửa hàng (tên, phí ship, thuế...) 
    ///           dùng chung mọi nơi, không tạo lại nhiều lần.
    /// </summary>
    public sealed class ShopConfiguration
    {
        // Instance duy nhất, dùng Lazy<T> để thread-safe và lazy initialization
        private static readonly Lazy<ShopConfiguration> _instance =
            new Lazy<ShopConfiguration>(() => new ShopConfiguration());

        // Constructor private: ngăn bên ngoài dùng new ShopConfiguration()
        private ShopConfiguration()
        {
            ShopName = "BookStore - Nhà Sách Online";
            ShippingFee = 30000m;
            TaxRate = 0.1m;
            FreeShippingThreshold = 300000m;
        }

        // Thuộc tính public để truy cập instance duy nhất
        public static ShopConfiguration Instance => _instance.Value;

        public string ShopName { get; private set; }
        public decimal ShippingFee { get; private set; }      // Phí vận chuyển
        public decimal TaxRate { get; private set; }           // Thuế VAT
        public decimal FreeShippingThreshold { get; private set; } // Ngưỡng miễn phí ship

        /// <summary>
        /// Tính phí ship: miễn phí nếu đơn hàng vượt ngưỡng
        /// </summary>
        public decimal CalculateShipping(decimal orderTotal)
        {
            return orderTotal >= FreeShippingThreshold ? 0 : ShippingFee;
        }
    }
}