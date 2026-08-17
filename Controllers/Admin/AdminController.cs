using BookStoreApp.Data;
using BookStoreApp.Models;
using BookStoreApp.Patterns.Prototype;
using BookStoreApp.Patterns.Singleton;
using BookStoreApp.Patterns.TemplateMethod;
using BookStoreApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Area("Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly BookTemplateRegistry _templateRegistry;

        public AdminController(
            ApplicationDbContext db,
            UserManager<IdentityUser> userManager,
            IEmailService emailService)
        {
            _db = db;
            _userManager = userManager;
            _emailService = emailService;
            _templateRegistry = new BookTemplateRegistry();
        }

        // ── DASHBOARD ──
        public async Task<IActionResult> Index()
        {
            var cfg = ShopConfiguration.Instance;
            ViewBag.ShopName = cfg.ShopName;
            ViewBag.TotalBooks = await _db.Books.CountAsync();
            ViewBag.TotalOrders = await _db.Orders.CountAsync();
            ViewBag.TotalRevenue = await _db.Orders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
            ViewBag.TotalUsers = (await _userManager.GetUsersInRoleAsync("User")).Count;
            ViewBag.PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);

            ViewBag.RecentOrders = await _db.Orders
                .OrderByDescending(o => o.OrderDate).Take(5).ToListAsync();

            ViewBag.TopBooks = await _db.OrderDetails
                .Include(d => d.Book)
                .GroupBy(d => new { d.BookId, d.Book!.Title })
                .Select(g => new { g.Key.Title, TotalSold = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.TotalSold).Take(5).ToListAsync();

            // Dữ liệu cho Chart.js — doanh thu 6 tháng gần nhất
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);
            var monthlyRevenue = await _db.Orders
                .Where(o => o.OrderDate >= sixMonthsAgo)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Revenue = g.Sum(o => o.TotalAmount),
                    Count = g.Count()
                })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToListAsync();

            // Điền 0 cho tháng không có đơn
            var chartLabels = new List<string>();
            var chartRevenue = new List<decimal>();
            var chartOrders = new List<int>();

            for (int i = 5; i >= 0; i--)
            {
                var d = DateTime.Now.AddMonths(-i);
                chartLabels.Add($"T{d.Month}/{d.Year % 100}");
                var found = monthlyRevenue.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);
                chartRevenue.Add(found?.Revenue ?? 0);
                chartOrders.Add(found?.Count ?? 0);
            }

            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(chartLabels);
            ViewBag.ChartRevenue = System.Text.Json.JsonSerializer.Serialize(chartRevenue);
            ViewBag.ChartOrders = System.Text.Json.JsonSerializer.Serialize(chartOrders);

            // Phân bố trạng thái đơn hàng cho Pie chart
            var statusDist = await _db.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();
            ViewBag.StatusLabels = System.Text.Json.JsonSerializer.Serialize(statusDist.Select(x => x.Status).ToList());
            ViewBag.StatusCounts = System.Text.Json.JsonSerializer.Serialize(statusDist.Select(x => x.Count).ToList());

            return View();
        }

        // ── SÁCH ──
        public async Task<IActionResult> Books(string? search)
        {
            IQueryable<Book> q = _db.Books.Include(b => b.Category);
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(b => b.Title.Contains(search) || b.Author.Contains(search));
            ViewBag.Search = search;
            ViewBag.Categories = await _db.Categories.ToListAsync();
            return View(await q.OrderByDescending(b => b.Id).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> AddBook()
        {
            ViewBag.Categories = await _db.Categories.ToListAsync();
            return View(new Book());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBook(Book book)
        {
            if (!ModelState.IsValid) { ViewBag.Categories = await _db.Categories.ToListAsync(); return View(book); }
            book.CreatedAt = DateTime.Now;
            _db.Books.Add(book);
            await _db.SaveChangesAsync();
            TempData["Message"] = $"✅ Đã thêm sách '{book.Title}'!";
            return RedirectToAction("Books");
        }

        [HttpGet]
        public async Task<IActionResult> EditBook(int id)
        {
            var book = await _db.Books.FindAsync(id);
            if (book == null) return NotFound();
            ViewBag.Categories = await _db.Categories.ToListAsync();
            return View(book);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditBook(Book book)
        {
            if (!ModelState.IsValid) { ViewBag.Categories = await _db.Categories.ToListAsync(); return View(book); }
            _db.Books.Update(book);
            await _db.SaveChangesAsync();
            TempData["Message"] = $"✅ Đã cập nhật '{book.Title}'!";
            return RedirectToAction("Books");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBook(int id)
        {
            var book = await _db.Books.FindAsync(id);
            if (book != null) { _db.Books.Remove(book); await _db.SaveChangesAsync(); TempData["Message"] = $"🗑️ Đã xóa '{book.Title}'."; }
            return RedirectToAction("Books");
        }

        public async Task<IActionResult> CloneBook(string templateKey)
        {
            var cloned = _templateRegistry.GetClone(templateKey);
            if (cloned == null) { TempData["Error"] = "Template không tồn tại!"; return RedirectToAction("Books"); }
            ViewBag.Categories = await _db.Categories.ToListAsync();
            ViewBag.IsClone = true;
            return View("AddBook", new Book { Title = cloned.Title, Author = cloned.Author, Price = cloned.Price, CategoryId = cloned.CategoryId, Description = cloned.Description, Stock = cloned.Stock });
        }

        // ── DANH MỤC ──
        public async Task<IActionResult> Categories() =>
            View(await _db.Categories.Include(c => c.Books).ToListAsync());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(string name, string? description)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                _db.Categories.Add(new Category { Name = name, Description = description });
                await _db.SaveChangesAsync();
                TempData["Message"] = $"✅ Đã thêm danh mục '{name}'!";
            }
            return RedirectToAction("Categories");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var cat = await _db.Categories.FindAsync(id);
            if (cat != null) { _db.Categories.Remove(cat); await _db.SaveChangesAsync(); }
            return RedirectToAction("Categories");
        }

        // ── ĐƠN HÀNG ──
        public async Task<IActionResult> Orders(string? status)
        {
            IQueryable<Order> q = _db.Orders
                .Include(o => o.OrderDetails!).ThenInclude(d => d.Book)
                .OrderByDescending(o => o.OrderDate);
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<OrderStatus>(status, out var s))
                q = q.Where(o => o.Status == s);
            ViewBag.StatusFilter = status;
            ViewBag.StatusCounts = await _db.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);
            return View(await q.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            var order = await _db.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _db.SaveChangesAsync();

                // Gửi email thông báo thay đổi trạng thái
                var user = await _userManager.FindByIdAsync(order.UserId);
                if (user?.Email != null)
                {
                    _ = Task.Run(async () => {
                        try { await _emailService.SendOrderStatusUpdateAsync(user.Email, user.Email.Split('@')[0], orderId, status.ToString()); }
                        catch (Exception ex) { Console.WriteLine($"[Email error] {ex.Message}"); }
                    });
                }

                TempData["Message"] = $"✅ Cập nhật đơn #{orderId} → {status}";
            }
            return RedirectToAction("Orders");
        }

        // ── NGƯỜI DÙNG ──
        public async Task<IActionResult> Users()
        {
            var users = _userManager.Users.ToList();
            var userList = new List<(IdentityUser User, IList<string> Roles)>();
            foreach (var u in users) userList.Add((u, await _userManager.GetRolesAsync(u)));
            return View(userList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRole(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();
            if (await _userManager.IsInRoleAsync(user, role)) await _userManager.RemoveFromRoleAsync(user, role);
            else await _userManager.AddToRoleAsync(user, role);
            return RedirectToAction("Users");
        }

        // ── BÁO CÁO ──
        public async Task<IActionResult> RevenueReport()
        {
            var data = await _db.OrderDetails.Include(d => d.Book)
                .GroupBy(d => d.Book!.Title)
                .Select(g => new { Title = g.Key, Qty = g.Sum(d => d.Quantity), Revenue = g.Sum(d => d.Quantity * d.UnitPrice) })
                .OrderByDescending(x => x.Revenue).ToListAsync();
            var rptData = data.Select(x => ValueTuple.Create(x.Title, x.Qty, x.Revenue)).ToList();
            var invData = (await _db.Books.Select(b => ValueTuple.Create(b.Title, b.Stock, b.Price)).ToListAsync());
            ReportGenerator rpt1 = new RevenueReport(rptData);
            ReportGenerator rpt2 = new InventoryReport(invData);
            ViewBag.RevenueReportContent = rpt1.GenerateReport();
            ViewBag.InventoryReportContent = rpt2.GenerateReport();
            ViewBag.TotalRevenue = data.Sum(x => x.Revenue);
            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(data.Take(6).Select(x => x.Title).ToList());
            ViewBag.ChartValues = System.Text.Json.JsonSerializer.Serialize(data.Take(6).Select(x => (double)x.Revenue).ToList());
            return View();
        }
    }
}
