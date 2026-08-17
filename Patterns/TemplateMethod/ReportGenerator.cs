using System.Text;

namespace BookStoreApp.Patterns.TemplateMethod
{
    /// <summary>
    /// TEMPLATE METHOD PATTERN
    /// Mục đích: Định nghĩa bộ khung (skeleton) của thuật toán trong base class,
    ///           để subclass override các bước cụ thể mà không thay đổi cấu trúc.
    /// Ứng dụng: Xuất báo cáo — cùng quy trình (Header→Data→Footer) nhưng nội dung khác nhau.
    /// </summary>
    public abstract class ReportGenerator
    {
        // Template Method — đây là phương thức chính, không override (sealed)
        public  string GenerateReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine(GenerateHeader());   // Bước 1: Tiêu đề
            sb.AppendLine(GenerateBody());     // Bước 2: Nội dung (abstract — subclass viết)
            sb.AppendLine(GenerateFooter());   // Bước 3: Chân trang
            return sb.ToString();
        }

        // Bước chung — đã cài đặt sẵn
        protected virtual string GenerateHeader()
            => $"=== BÁO CÁO: {GetReportTitle()} | {DateTime.Now:dd/MM/yyyy HH:mm} ===";

        protected virtual string GenerateFooter()
            => $"=== Kết thúc báo cáo ===\n";

        // Bước trừu tượng — subclass BẮT BUỘC implement
        protected abstract string GenerateBody();
        protected abstract string GetReportTitle();
    }

    // Concrete Class 1: Báo cáo doanh thu
    public class RevenueReport : ReportGenerator
    {
        private readonly List<(string BookTitle, int Qty, decimal Revenue)> _data;

        public RevenueReport(List<(string, int, decimal)> data)
        {
            _data = data;
        }

        protected override string GetReportTitle() => "DOANH THU SÁCH";

        protected override string GenerateBody()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{"Tên sách",-30} {"SL",5} {"Doanh thu",15}");
            sb.AppendLine(new string('-', 52));
            decimal total = 0;
            foreach (var (title, qty, rev) in _data)
            {
                sb.AppendLine($"{title,-30} {qty,5} {rev,14:N0}đ");
                total += rev;
            }
            sb.AppendLine(new string('-', 52));
            sb.AppendLine($"{"TỔNG CỘNG",-30} {"",-5} {total,14:N0}đ");
            return sb.ToString();
        }
    }

    // Concrete Class 2: Báo cáo tồn kho
    public class InventoryReport : ReportGenerator
    {
        private readonly List<(string BookTitle, int Stock, decimal Price)> _data;

        public InventoryReport(List<(string, int, decimal)> data)
        {
            _data = data;
        }

        protected override string GetReportTitle() => "TỒN KHO SÁCH";

        protected override string GenerateBody()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{"Tên sách",-30} {"Tồn kho",10} {"Giá",15}");
            sb.AppendLine(new string('-', 57));
            foreach (var (title, stock, price) in _data)
            {
                var warning = stock < 10 ? " ⚠️ SắpHết" : "";
                sb.AppendLine($"{title,-30} {stock,10} {price,14:N0}đ{warning}");
            }
            return sb.ToString();
        }
    }
}