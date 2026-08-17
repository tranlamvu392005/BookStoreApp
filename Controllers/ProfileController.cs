using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Controllers
{
    [Authorize]
    public class ProfileController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public ProfileController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET /Profile
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var profile = await _db.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id)
                ?? new UserProfile { UserId = user.Id };

            // Thống kê cho trang profile
            ViewBag.TotalOrders = await _db.Orders.CountAsync(o => o.UserId == user.Id);
            ViewBag.TotalReviews = await _db.Reviews.CountAsync(r => r.UserId == user.Id);
            ViewBag.TotalWishlist = await _db.WishlistItems.CountAsync(w => w.UserId == user.Id);
            ViewBag.UserEmail = user.Email;
            ViewBag.MemberSince = user.Id; // dùng để hiển thị

            // Đơn hàng gần nhất
            ViewBag.RecentOrders = await _db.Orders
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate)
                .Take(3)
                .ToListAsync();

            return View(profile);
        }

        // POST /Profile/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(UserProfile model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var existing = await _db.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id);

            if (existing == null)
            {
                model.UserId = user.Id;
                model.UpdatedAt = DateTime.Now;
                _db.UserProfiles.Add(model);
            }
            else
            {
                existing.FullName = model.FullName;
                existing.Phone = model.Phone;
                existing.BirthDate = model.BirthDate;
                existing.DefaultAddress = model.DefaultAddress;
                existing.City = model.City;
                existing.UpdatedAt = DateTime.Now;
            }

            await _db.SaveChangesAsync();
            TempData["Message"] = "✅ Cập nhật thông tin thành công!";
            return RedirectToAction("Index");
        }
    }
}
