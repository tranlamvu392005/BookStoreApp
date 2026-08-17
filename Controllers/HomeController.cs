using BookStoreApp.Data;
using BookStoreApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Microsoft.AspNetCore.Identity; // 🔥 THÊM

namespace BookStoreApp.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _db;

        // 🔥 THÊM
        private readonly UserManager<IdentityUser> _userManager;

        public HomeController(ApplicationDbContext db, UserManager<IdentityUser> userManager) // 🔥 THÊM
        {
            _db = db;
            _userManager = userManager; // 🔥 THÊM
        }

        public async Task<IActionResult> Index()
        {
            // 🔥 THÊM PHẦN NÀY (REDIRECT ADMIN)
            if (User.Identity.IsAuthenticated)
            {
                var user = await _userManager.GetUserAsync(User);

                if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Admin", new { area = "Admin" });
                }
            }

            // ===== CODE CŨ GIỮ NGUYÊN =====
            var featured = await _db.Books
                .Include(b => b.Category)
                .OrderByDescending(b => b.CreatedAt)
                .Take(8)
                .ToListAsync();

            ViewBag.FeaturedBooks = featured;
            ViewBag.Categories = await _db.Categories.ToListAsync();

            return View();
        }

        public IActionResult Privacy() => View();
    }
}