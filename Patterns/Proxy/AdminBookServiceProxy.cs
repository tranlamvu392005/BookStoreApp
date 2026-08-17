namespace BookStoreApp.Patterns.Proxy
{
    /// <summary>
    /// PROXY PATTERN
    /// Mục đích: Cung cấp object thay thế (proxy) kiểm soát truy cập tới object thật.
    /// Ứng dụng: Proxy bảo vệ — kiểm tra quyền admin trước khi cho phép thêm/sửa/xóa sách.
    /// </summary>

    // Subject interface — cả RealService và Proxy đều implement
    public interface IAdminBookService
    {
        bool AddBook(string title, decimal price, string requestingUserRole);
        bool DeleteBook(int bookId, string requestingUserRole);
        bool UpdatePrice(int bookId, decimal newPrice, string requestingUserRole);
    }

    // Real Subject — thực sự thực hiện công việc
    public class RealAdminBookService : IAdminBookService
    {
        public bool AddBook(string title, decimal price, string requestingUserRole)
        {
            Console.WriteLine($"[RealService] Đã thêm sách '{title}' giá {price:N0}đ");
            return true;
        }

        public bool DeleteBook(int bookId, string requestingUserRole)
        {
            Console.WriteLine($"[RealService] Đã xóa sách ID={bookId}");
            return true;
        }

        public bool UpdatePrice(int bookId, decimal newPrice, string requestingUserRole)
        {
            Console.WriteLine($"[RealService] Đã cập nhật giá sách ID={bookId} thành {newPrice:N0}đ");
            return true;
        }
    }

    // Proxy — Protection Proxy: kiểm tra quyền trước khi ủy quyền cho RealService
    public class AdminBookServiceProxy : IAdminBookService
    {
        private readonly RealAdminBookService _realService = new();
        private const string AdminRole = "Admin";

        // Kiểm tra xem user có quyền admin không
        private bool IsAuthorized(string role)
        {
            if (role != AdminRole)
            {
                Console.WriteLine($"[PROXY] Từ chối: role '{role}' không đủ quyền Admin!");
                return false;
            }
            return true;
        }

        public bool AddBook(string title, decimal price, string requestingUserRole)
        {
            if (!IsAuthorized(requestingUserRole)) return false;
            Console.WriteLine("[PROXY] Quyền hợp lệ. Chuyển tiếp tới RealService...");
            return _realService.AddBook(title, price, requestingUserRole);
        }

        public bool DeleteBook(int bookId, string requestingUserRole)
        {
            if (!IsAuthorized(requestingUserRole)) return false;
            Console.WriteLine("[PROXY] Quyền hợp lệ. Chuyển tiếp tới RealService...");
            return _realService.DeleteBook(bookId, requestingUserRole);
        }

        public bool UpdatePrice(int bookId, decimal newPrice, string requestingUserRole)
        {
            if (!IsAuthorized(requestingUserRole)) return false;
            Console.WriteLine("[PROXY] Quyền hợp lệ. Chuyển tiếp tới RealService...");
            return _realService.UpdatePrice(bookId, newPrice, requestingUserRole);
        }
    }
}