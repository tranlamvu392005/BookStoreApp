namespace BookStoreApp.Patterns.Prototype
{
    /// <summary>
    /// PROTOTYPE PATTERN
    /// Mục đích: Tạo object mới bằng cách sao chép (clone) một object mẫu có sẵn,
    ///           thay vì khởi tạo từ đầu.
    /// Ứng dụng: Admin clone một sách template để thêm nhanh sách mới cùng thể loại/giá.
    /// </summary>

    // Prototype interface
    public interface IBookPrototype
    {
        IBookPrototype Clone();
    }

    // Concrete Prototype — Sách có thể clone
    public class BookTemplate : IBookPrototype
    {
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int CategoryId { get; set; }
        public string? Description { get; set; }
        public int Stock { get; set; }

        // Shallow Clone: tạo bản sao
        public IBookPrototype Clone()
        {
            return (IBookPrototype)this.MemberwiseClone();
        }

        // Deep Clone nếu cần (khi có reference type bên trong)
        public BookTemplate DeepClone()
        {
            return new BookTemplate
            {
                Title = this.Title + " (Bản sao)",
                Author = this.Author,
                Price = this.Price,
                CategoryId = this.CategoryId,
                Description = this.Description,
                Stock = this.Stock
            };
        }

        public override string ToString()
            => $"'{Title}' - {Author} - {Price:N0}đ (Category {CategoryId})";
    }

    // Registry: quản lý các template mẫu
    public class BookTemplateRegistry
    {
        private readonly Dictionary<string, BookTemplate> _templates = new();

        public BookTemplateRegistry()
        {
            // Đăng ký sẵn một số template
            _templates["tech"] = new BookTemplate
            {
                Title = "Sách Công Nghệ",
                Author = "Tác giả mẫu",
                Price = 150000,
                CategoryId = 3,
                Description = "Mô tả sách công nghệ",
                Stock = 50
            };

            _templates["novel"] = new BookTemplate
            {
                Title = "Tiểu Thuyết",
                Author = "Tác giả mẫu",
                Price = 80000,
                CategoryId = 1,
                Description = "Mô tả tiểu thuyết",
                Stock = 100
            };
        }

        // Lấy clone từ registry
        public BookTemplate? GetClone(string key)
        {
            return _templates.TryGetValue(key, out var template)
                ? template.DeepClone()
                : null;
        }
    }
}