namespace BookStoreApp.Patterns.Strategy
{
    /// <summary>
    /// STRATEGY PATTERN
    /// Mục đích: Định nghĩa nhóm các thuật toán, đóng gói từng thuật toán,
    ///           cho phép chúng thay thế nhau linh hoạt.
    /// Ứng dụng: Các chiến lược tính giá/khuyến mãi cho đơn hàng.
    /// </summary>

    // Strategy interface
    public interface IPricingStrategy
    {
        decimal ApplyDiscount(decimal originalPrice);
        string Description { get; }
    }

    // Concrete Strategy 1: Giá gốc, không giảm
    public class NormalPricingStrategy : IPricingStrategy
    {
        public string Description => "Giá thông thường";
        public decimal ApplyDiscount(decimal originalPrice) => originalPrice;
    }

    // Concrete Strategy 2: Giảm theo %
    public class PercentageDiscountStrategy : IPricingStrategy
    {
        private readonly decimal _discountPercent;

        public PercentageDiscountStrategy(decimal percent)
        {
            _discountPercent = percent;
        }

        public string Description => $"Giảm {_discountPercent}%";

        public decimal ApplyDiscount(decimal originalPrice)
            => originalPrice * (1 - _discountPercent / 100);
    }

    // Concrete Strategy 3: Giảm số tiền cố định
    public class FixedDiscountStrategy : IPricingStrategy
    {
        private readonly decimal _discountAmount;

        public FixedDiscountStrategy(decimal amount)
        {
            _discountAmount = amount;
        }

        public string Description => $"Giảm {_discountAmount:N0}đ";

        public decimal ApplyDiscount(decimal originalPrice)
            => Math.Max(0, originalPrice - _discountAmount);
    }

    // Concrete Strategy 4: Khách VIP — giảm 20%
    public class VipPricingStrategy : IPricingStrategy
    {
        public string Description => "Giá VIP (giảm 20%)";
        public decimal ApplyDiscount(decimal originalPrice) => originalPrice * 0.8m;
    }

    // Context: sử dụng strategy
    public class PriceCalculator
    {
        private IPricingStrategy _strategy;

        public PriceCalculator(IPricingStrategy strategy)
        {
            _strategy = strategy;
        }

        // Cho phép thay đổi strategy runtime
        public void SetStrategy(IPricingStrategy strategy) => _strategy = strategy;

        public decimal Calculate(decimal originalPrice) => _strategy.ApplyDiscount(originalPrice);

        public string GetStrategyDescription() => _strategy.Description;
    }
}