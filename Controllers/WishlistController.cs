using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Controllers
{
    [Authorize]
    public class WishlistController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public WishlistController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET /Wishlist
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var items = await _db.WishlistItems
                .Where(w => w.UserId == user!.Id)
                .Include(w => w.Book).ThenInclude(b => b!.Category)
                .OrderByDescending(w => w.AddedAt)
                .ToListAsync();
            return View(items);
        }

        // POST /Wishlist/Toggle — thêm nếu chưa có, xóa nếu đã có
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int bookId, string? returnUrl)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var existing = await _db.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == user.Id && w.BookId == bookId);

            if (existing != null)
            {
                _db.WishlistItems.Remove(existing);
                TempData["Message"] = "Đã xóa khỏi danh sách yêu thích.";
            }
            else
            {
                _db.WishlistItems.Add(new WishlistItem
                {
                    UserId = user.Id,
                    BookId = bookId,
                    AddedAt = DateTime.Now
                });
                TempData["Message"] = "❤️ Đã thêm vào danh sách yêu thích!";
            }

            await _db.SaveChangesAsync();
            return Redirect(returnUrl ?? "/Wishlist");
        }

        // POST /Wishlist/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int bookId)
        {
            var user = await _userManager.GetUserAsync(User);
            var item = await _db.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == user!.Id && w.BookId == bookId);

            if (item != null)
            {
                _db.WishlistItems.Remove(item);
                await _db.SaveChangesAsync();
            }
            TempData["Message"] = "Đã xóa khỏi danh sách yêu thích.";
            return RedirectToAction("Index");
        }
    }
}
