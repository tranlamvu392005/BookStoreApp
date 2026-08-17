using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Controllers
{
    /// <summary>
    /// ReviewController — Xử lý chức năng đánh giá sách.
    /// Route: /Review/...
    /// </summary>
    [Authorize]   // phải đăng nhập mới đánh giá được
    public class ReviewController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public ReviewController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // ──────────────────────────────────────────────
        // GET /Review/Create?orderId=2&bookId=5
        // Hiển thị form đánh giá
        // ──────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Create(int orderId, int bookId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // 1. Kiểm tra đơn hàng có thuộc user này không
            var order = await _db.Orders
                .Include(o => o.OrderDetails!)
                    .ThenInclude(d => d.Book)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user.Id);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("MyOrders", "Order");
            }

            // 2. Kiểm tra sách có trong đơn hàng không
            var orderDetail = order.OrderDetails?.FirstOrDefault(d => d.BookId == bookId);
            if (orderDetail == null)
            {
                TempData["Error"] = "Sách này không có trong đơn hàng!";
                return RedirectToAction("MyOrders", "Order");
            }

            // 3. Kiểm tra đã đánh giá chưa
            var existing = await _db.Reviews
                .FirstOrDefaultAsync(r => r.UserId == user.Id && r.BookId == bookId);

            if (existing != null)
            {
                TempData["Error"] = $"Bạn đã đánh giá sách '{orderDetail.Book?.Title}' rồi!";
                return RedirectToAction("MyOrders", "Order");
            }

            // 4. Truyền dữ liệu sang View
            ViewBag.Order = order;
            ViewBag.Book = orderDetail.Book;
            ViewBag.BookId = bookId;
            ViewBag.OrderId = orderId;

            return View();
        }

        // ──────────────────────────────────────────────
        // POST /Review/Create
        // Lưu đánh giá vào DB
        // ──────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int orderId, int bookId, int rating, string? comment)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // Validate rating
            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "Vui lòng chọn số sao (1-5)!";
                return RedirectToAction("Create", new { orderId, bookId });
            }

            // Kiểm tra đã review chưa (tránh duplicate)
            var existing = await _db.Reviews
                .FirstOrDefaultAsync(r => r.UserId == user.Id && r.BookId == bookId);

            if (existing != null)
            {
                TempData["Error"] = "Bạn đã đánh giá sách này rồi!";
                return RedirectToAction("MyOrders", "Order");
            }

            // Lưu review
            var review = new Review
            {
                BookId = bookId,
                OrderId = orderId,
                UserId = user.Id,
                UserName = user.Email?.Split('@')[0] ?? "Người dùng",  // lấy phần trước @
                Rating = rating,
                Comment = comment?.Trim(),
                CreatedAt = DateTime.Now
            };

            _db.Reviews.Add(review);
            await _db.SaveChangesAsync();

            TempData["Message"] = "✅ Cảm ơn bạn đã đánh giá!";
            return RedirectToAction("MyOrders", "Order");
        }

        // ──────────────────────────────────────────────
        // GET /Review/BookReviews/5
        // Hiển thị tất cả đánh giá của 1 cuốn sách (dùng trong Details)
        // ──────────────────────────────────────────────
        [AllowAnonymous]
        public async Task<IActionResult> BookReviews(int id)
        {
            var reviews = await _db.Reviews
                .Where(r => r.BookId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var book = await _db.Books.FindAsync(id);
            ViewBag.Book = book;
            return View(reviews);
        }

        // ──────────────────────────────────────────────
        // POST /Review/Delete/3
        // Xóa review (chỉ chủ sở hữu)
        // ──────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var review = await _db.Reviews
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == user!.Id);

            if (review != null)
            {
                _db.Reviews.Remove(review);
                await _db.SaveChangesAsync();
                TempData["Message"] = "Đã xóa đánh giá.";
            }
            return RedirectToAction("MyOrders", "Order");
        }
    }
}
