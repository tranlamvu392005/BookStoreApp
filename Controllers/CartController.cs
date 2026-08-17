using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BookStoreApp.Controllers
{
    // KHÔNG có [Area] — đây là controller User bình thường
    // route sẽ là /Cart/...
    [Authorize]
    public class CartController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private const string CartKey = "Cart";

        public CartController(ApplicationDbContext db)
        {
            _db = db;
        }

        // ── Helpers đọc/ghi Session ──
        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartKey);
            if (string.IsNullOrEmpty(json)) return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
        }

        // GET /Cart
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // POST /Cart/AddToCart
        [HttpPost]
        public async Task<IActionResult> AddToCart(int bookId, int quantity = 1)
        {
            var book = await _db.Books.FindAsync(bookId);
            if (book == null)
            {
                TempData["Error"] = "Không tìm thấy sách!";
                return RedirectToAction("Index", "Books");
            }

            if (book.Stock <= 0)
            {
                TempData["Error"] = $"Sách '{book.Title}' đã hết hàng!";
                return RedirectToAction("Details", "Books", new { id = bookId });
            }

            var cart = GetCart();
            var existing = cart.FirstOrDefault(c => c.BookId == bookId);

            if (existing != null)
            {
                // Kiểm tra không vượt tồn kho
                if (existing.Quantity + quantity > book.Stock)
                {
                    TempData["Error"] = $"Chỉ còn {book.Stock} cuốn trong kho!";
                    return RedirectToAction("Details", "Books", new { id = bookId });
                }
                existing.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    BookId = book.Id,
                    Title = book.Title,
                    Price = book.Price,
                    Quantity = quantity,
                    ImageUrl = book.ImageUrl
                });
            }

            SaveCart(cart);
            TempData["Message"] = $"✅ Đã thêm '{book.Title}' vào giỏ hàng!";

            // Quay lại trang trước (Details hoặc Books)
            return RedirectToAction("Details", "Books", new { id = bookId });
        }

        // POST /Cart/UpdateQuantity
        [HttpPost]
        public IActionResult UpdateQuantity(int bookId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.BookId == bookId);
            if (item != null)
            {
                if (quantity <= 0)
                    cart.Remove(item);
                else
                    item.Quantity = quantity;
            }
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // POST /Cart/RemoveFromCart
        [HttpPost]
        public IActionResult RemoveFromCart(int bookId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.BookId == bookId);
            SaveCart(cart);
            TempData["Message"] = "Đã xóa sách khỏi giỏ hàng.";
            return RedirectToAction("Index");
        }

        // POST /Cart/ClearCart
        [HttpPost]
        public IActionResult ClearCart()
        {
            HttpContext.Session.Remove(CartKey);
            TempData["Message"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction("Index");
        }
    }
}
