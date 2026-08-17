namespace BookStoreApp.Models
{
    /// <summary>
    /// Model đánh giá sách — lưu vào DB
    /// Mỗi user chỉ đánh giá 1 lần cho mỗi cuốn sách (unique: UserId + BookId)
    /// </summary>
    public class Review
    {
        public int Id { get; set; }

        // Sách được đánh giá
        public int BookId { get; set; }
        public Book? Book { get; set; }

        // User đánh giá
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;   // lưu email rút gọn để hiển thị

        // Nội dung đánh giá
        public int Rating { get; set; }          // 1 → 5 sao
        public string? Comment { get; set; }     // Nội dung bình luận (tùy chọn)
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Từ đơn hàng nào (để xác minh đã mua)
        public int OrderId { get; set; }
        public Order? Order { get; set; }
    }
}