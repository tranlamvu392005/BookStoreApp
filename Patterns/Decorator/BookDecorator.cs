namespace BookStoreApp.Patterns.Decorator
{
    /// <summary>
    /// DECORATOR PATTERN
    /// Mục đích: Thêm hành vi/chức năng mới cho object mà không thay đổi class gốc.
    /// Ứng dụng: Thêm nhãn "Hot", "Sale", "New" vào sách để hiển thị trên UI.
    /// </summary>

    // Component interface
    public interface IBookDisplay
    {
        string GetTitle();
        string GetBadges();      // Nhãn hiển thị
        decimal GetDisplayPrice();
    }

    // Concrete Component — sách cơ bản
    public class BasicBookDisplay : IBookDisplay
    {
        private readonly string _title;
        private readonly decimal _price;

        public BasicBookDisplay(string title, decimal price)
        {
            _title = title;
            _price = price;
        }

        public string GetTitle() => _title;
        public string GetBadges() => string.Empty;
        public decimal GetDisplayPrice() => _price;
    }

    // Base Decorator — abstract, giữ reference tới component
    public abstract class BookDecorator : IBookDisplay
    {
        protected readonly IBookDisplay _bookDisplay;

        protected BookDecorator(IBookDisplay bookDisplay)
        {
            _bookDisplay = bookDisplay;
        }

        public virtual string GetTitle() => _bookDisplay.GetTitle();
        public virtual string GetBadges() => _bookDisplay.GetBadges();
        public virtual decimal GetDisplayPrice() => _bookDisplay.GetDisplayPrice();
    }

    // Concrete Decorator 1: Thêm nhãn "🔥 Hot"
    public class HotBookDecorator : BookDecorator
    {
        public HotBookDecorator(IBookDisplay bookDisplay) : base(bookDisplay) { }

        public override string GetBadges()
            => _bookDisplay.GetBadges() + " 🔥Hot";
    }

    // Concrete Decorator 2: Thêm nhãn "Mới" + [NEW] vào title
    public class NewBookDecorator : BookDecorator
    {
        public NewBookDecorator(IBookDisplay bookDisplay) : base(bookDisplay) { }

        public override string GetTitle() => "[NEW] " + _bookDisplay.GetTitle();
        public override string GetBadges() => _bookDisplay.GetBadges() + " ✨Mới";
    }

    // Concrete Decorator 3: Sale — hiển thị giá giảm
    public class SaleBookDecorator : BookDecorator
    {
        private readonly decimal _salePercent;

        public SaleBookDecorator(IBookDisplay bookDisplay, decimal salePercent) : base(bookDisplay)
        {
            _salePercent = salePercent;
        }

        public override string GetBadges()
            => _bookDisplay.GetBadges() + $" 🏷️Sale {_salePercent}%";

        public override decimal GetDisplayPrice()
            => _bookDisplay.GetDisplayPrice() * (1 - _salePercent / 100);
    }
}