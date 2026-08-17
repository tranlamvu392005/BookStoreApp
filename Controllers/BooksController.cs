using BookStoreApp.Data;
using BookStoreApp.Models;
using BookStoreApp.Patterns.Decorator;
using BookStoreApp.Patterns.Iterator;
using BookStoreApp.Patterns.Strategy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


namespace BookStoreApp.Controllers
{
    public class BooksController : BaseController
    {
        private readonly ApplicationDbContext _db;

        public BooksController(ApplicationDbContext db) { _db = db; }

        // GET /Books  — tìm kiếm nâng cao
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            string? sort,
            decimal? minPrice,
            decimal? maxPrice,
            int? minRating)
        {
            IQueryable<Book> query = _db.Books.Include(b => b.Category);

            // Lọc từ khóa
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(b =>
                    b.Title.Contains(search) ||
                    b.Author.Contains(search) ||
                    (b.Description != null && b.Description.Contains(search)));
            }

            // Lọc danh mục
            if (categoryId.HasValue)
                query = query.Where(b => b.CategoryId == categoryId.Value);

            // Lọc giá min/max
            if (minPrice.HasValue)
                query = query.Where(b => b.Price >= minPrice.Value);
            if (maxPrice.HasValue)
                query = query.Where(b => b.Price <= maxPrice.Value);

            // Lọc theo rating trung bình ≥ N sao
            // Lấy avgRating từ Reviews rồi join
            var bookIds = query.Select(b => b.Id).ToList();
            if (minRating.HasValue && minRating > 0)
            {
                var qualifiedIds = await _db.Reviews
                    .Where(r => bookIds.Contains(r.BookId))
                    .GroupBy(r => r.BookId)
                    .Where(g => g.Average(r => r.Rating) >= minRating.Value)
                    .Select(g => g.Key)
                    .ToListAsync();
                query = query.Where(b => qualifiedIds.Contains(b.Id));
            }

            var books = await query.ToListAsync();

            // Tính avg rating cho từng sách (dùng sau)
            var allBookIds = books.Select(b => b.Id).ToList();
            var ratingsDict = await _db.Reviews
                .Where(r => allBookIds.Contains(r.BookId))
                .GroupBy(r => r.BookId)
                .ToDictionaryAsync(g => g.Key, g => g.Average(r => (double)r.Rating));

            var soldDict = await _db.OrderDetails
                .Where(d => allBookIds.Contains(d.BookId))
                .GroupBy(d => d.BookId)
                .ToDictionaryAsync(g => g.Key, g => g.Sum(d => d.Quantity));

            ViewBag.RatingsDict = ratingsDict;
            ViewBag.SoldDict = soldDict;

            // Sắp xếp
            List<Book> sortedBooks = sort switch
            {
                "price_asc" => books.OrderBy(b => b.Price).ToList(),
                "price_desc" => books.OrderByDescending(b => b.Price).ToList(),
                "bestseller" => books.OrderByDescending(b => soldDict.TryGetValue(b.Id, out var s) ? s : 0).ToList(),
                "rating" => books.OrderByDescending(b => ratingsDict.TryGetValue(b.Id, out var r) ? r : 0).ToList(),
                "newest" => books.OrderByDescending(b => b.CreatedAt).ToList(),
                _ => books  // ITERATOR: stock filter mặc định
            };

            // Nếu không có sort cụ thể, dùng ITERATOR PATTERN
            if (string.IsNullOrEmpty(sort))
            {
                var collection = new BookCollection(books);
                var iterator = collection.CreateInStockIterator();
                sortedBooks = new List<Book>();
                while (iterator.HasNext()) sortedBooks.Add(iterator.Next());
            }

            // DECORATOR PATTERN: gắn nhãn
            var displayList = sortedBooks.Select(b => {
                IBookDisplay display = new BasicBookDisplay(b.Title, b.Price);
                if (b.CreatedAt >= DateTime.Now.AddDays(-30))
                    display = new NewBookDecorator(display);
                if (b.Stock < 20 && b.Stock > 0)
                    display = new HotBookDecorator(display);
                return new { Book = b, Display = display };
            }).ToList();

            // Thống kê giá để hiển thị slider
            var allPrices = await _db.Books.Select(b => b.Price).ToListAsync();

            ViewBag.DisplayBooks = displayList;
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Sort = sort;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.MinRating = minRating;
            ViewBag.Categories = await _db.Categories.ToListAsync();
            var categoryCounts = await _db.Categories
    .Select(c => new
    {
        CategoryId = c.Id,
        Count = _db.Books.Count(b => b.CategoryId == c.Id)
    })
    .ToListAsync();




            ViewBag.CategoryCounts = categoryCounts;
            ViewBag.GlobalMinPrice = allPrices.Any() ? (int)allPrices.Min() : 0;
            ViewBag.GlobalMaxPrice = allPrices.Any() ? (int)allPrices.Max() : 1000000;

            // Wishlist của user hiện tại
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _db.Users.Where(u => u.UserName == User.Identity.Name)
                    .Select(u => u.Id).FirstOrDefault();
                ViewBag.WishlistIds = (await _db.WishlistItems
     .Where(w => w.UserId == userId)
     .Select(w => w.BookId)
     .ToListAsync()).ToHashSet();
            }

            return View(sortedBooks);
        }

        // GET /Books/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var book = await _db.Books
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.Id == id);
            if (book == null) return NotFound();

            // STRATEGY PATTERN
            IPricingStrategy strategy = User.HasClaim("UserType", "VIP")
                ? new VipPricingStrategy() : new NormalPricingStrategy();
            var calc = new PriceCalculator(strategy);
            ViewBag.DisplayPrice = calc.Calculate(book.Price);
            ViewBag.PriceNote = calc.GetStrategyDescription();

            // Related books
            ViewBag.RelatedBooks = await _db.Books
                .Where(b => b.CategoryId == book.CategoryId && b.Id != book.Id)
                .Take(4).ToListAsync();

            // Reviews
            var reviews = await _db.Reviews
                .Where(r => r.BookId == id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            ViewBag.Reviews = reviews;
            ViewBag.ReviewCount = reviews.Count;
            ViewBag.AvgRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0.0;
            ViewBag.StarDist = Enumerable.Range(1, 5)
                .ToDictionary(s => s, s => reviews.Count(r => r.Rating == s));

            // Wishlist & review check
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _db.Users.Where(u => u.UserName == User.Identity.Name)
                    .Select(u => u.Id).FirstOrDefault();
                ViewBag.UserAlreadyReviewed = await _db.Reviews.AnyAsync(r => r.BookId == id && r.UserId == userId);
                ViewBag.ReviewableOrderId = await _db.Orders
                    .Where(o => o.UserId == userId && o.Status == OrderStatus.Delivered
                             && o.OrderDetails!.Any(d => d.BookId == id))
                    .Select(o => o.Id).FirstOrDefaultAsync();
                ViewBag.IsWishlisted = await _db.WishlistItems
                    .AnyAsync(w => w.UserId == userId && w.BookId == id);
            }



            return View(book);
        }
        [HttpGet]
        public async Task<IActionResult> SearchSuggestions(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
                return Json(new List<object>());

            var books = await _db.Books
                .Where(b => b.Title.Contains(keyword))
                .Select(b => new
                {
                    id = b.Id,
                    title = b.Title,
                    image = b.ImageUrl
                })
                .Take(5)
                .ToListAsync();

            return Json(books);
        }
    }
}
