using BookStoreApp.Data;
using BookStoreApp.Models;
using BookStoreApp.Patterns.Facade;
using BookStoreApp.Patterns.Observer;
using BookStoreApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BookStoreApp.Controllers
{
    [Authorize]
    public class OrderController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailService _emailService;
        private const string CartKey = "Cart";

        public OrderController(
            ApplicationDbContext db,
            UserManager<IdentityUser> userManager,
            IEmailService emailService)
        {
            _db = db;
            _userManager = userManager;
            _emailService = emailService;
        }

        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartKey);
            return string.IsNullOrEmpty(json) ? new() : JsonSerializer.Deserialize<List<CartItem>>(json) ?? new();
        }

        // GET /Order/Checkout
        public IActionResult Checkout()
        {
            var cart = GetCart();
            if (!cart.Any()) { TempData["Error"] = "Giỏ hàng trống!"; return RedirectToAction("Index", "Cart"); }
            return View(cart);
        }

        // POST /Order/PlaceOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(string shippingAddress, string? receiverName, string? phone)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var cart = GetCart();
            if (!cart.Any()) { TempData["Error"] = "Giỏ hàng trống!"; return RedirectToAction("Checkout"); }

            // OBSERVER PATTERN
            var eventMgr = new OrderEventManager();
            eventMgr.Subscribe(new EmailConfirmationObserver());
            eventMgr.Subscribe(new InventoryObserver());
            eventMgr.Subscribe(new OrderLogObserver());

            // FACADE PATTERN
            var facade = new OrderFacade(eventMgr);
            var items = cart.Select(c => (c.BookId, c.Quantity)).ToList();
            var total = cart.Sum(c => c.Subtotal);

            var (success, message, _) = facade.PlaceOrder(user.Id, user.Email ?? "", items, total);
            if (!success) { TempData["Error"] = message; return RedirectToAction("Checkout"); }

            // Lưu DB
            var order = new Order
            {
                UserId = user.Id,
                TotalAmount = total,
                ShippingAddress = shippingAddress,
                Status = OrderStatus.Pending,
                OrderDate = DateTime.Now
            };
            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            foreach (var item in cart)
            {
                _db.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.Id,
                    BookId = item.BookId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Price
                });
                var book = await _db.Books.FindAsync(item.BookId);
                if (book != null && book.Stock >= item.Quantity) book.Stock -= item.Quantity;
            }
            await _db.SaveChangesAsync();
            HttpContext.Session.Remove(CartKey);

            // Gửi email xác nhận (thật sự qua SMTP)
            var displayName = receiverName ?? user.Email?.Split('@')[0] ?? "Khách hàng";
            _ = Task.Run(async () => {
                try { await _emailService.SendOrderConfirmationAsync(user.Email!, displayName, order.Id, total); }
                catch (Exception ex) { Console.WriteLine($"[Email error] {ex.Message}"); }
            });

            TempData["Message"] = "🎉 Đặt hàng thành công! Email xác nhận đã được gửi.";
            return RedirectToAction("OrderSuccess", new { id = order.Id });
        }

        // GET /Order/OrderSuccess/5
        public async Task<IActionResult> OrderSuccess(int id)
        {
            var order = await _db.Orders
                .Include(o => o.OrderDetails!).ThenInclude(d => d.Book)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            return View(order);
        }

        // GET /Order/MyOrders
        public async Task<IActionResult> MyOrders()
        {
            var user = await _userManager.GetUserAsync(User);
            var orders = await _db.Orders
                .Where(o => o.UserId == user!.Id)
                .Include(o => o.OrderDetails!).ThenInclude(d => d.Book)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var reviewedIds = await _db.Reviews
                .Where(r => r.UserId == user!.Id)
                .Select(r => r.BookId).ToListAsync();

            ViewBag.ReviewedBookIds = reviewedIds;
            return View(orders);
        }

        // POST /Order/CancelOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            var user = await _userManager.GetUserAsync(User);
            var order = await _db.Orders
                .Include(o => o.OrderDetails!)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user!.Id);

            if (order == null) { TempData["Error"] = "Không tìm thấy đơn hàng!"; return RedirectToAction("MyOrders"); }

            // Chỉ hủy được đơn Pending hoặc Confirmed
            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                TempData["Error"] = "Không thể hủy đơn hàng đang giao hoặc đã giao!";
                return RedirectToAction("MyOrders");
            }

            // Hoàn lại tồn kho
            foreach (var detail in order.OrderDetails!)
            {
                var book = await _db.Books.FindAsync(detail.BookId);
                if (book != null) book.Stock += detail.Quantity;
            }

            order.Status = OrderStatus.Cancelled;
            await _db.SaveChangesAsync();

            // Gửi email thông báo hủy
            _ = Task.Run(async () => {
                try
                {
                    await _emailService.SendOrderStatusUpdateAsync(
                        user!.Email!, user.Email!.Split('@')[0], orderId, "Cancelled");
                }
                catch (Exception ex) { Console.WriteLine($"[Email error] {ex.Message}"); }
            });

            TempData["Message"] = $"Đã hủy đơn hàng #{orderId}. Tồn kho đã được hoàn lại.";
            return RedirectToAction("MyOrders");
        }
    }
}
