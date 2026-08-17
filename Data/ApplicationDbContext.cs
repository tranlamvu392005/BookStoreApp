using BookStoreApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApp.Data
{
    // ApplicationDbContext kế thừa IdentityDbContext để tích hợp ASP.NET Identity
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Book> Books { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Review> Reviews { get; set; }

        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Seed dữ liệu mẫu cho Category
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Văn học", Description = "Sách văn học trong và ngoài nước" },
                new Category { Id = 2, Name = "Kỹ năng sống", Description = "Sách phát triển bản thân" },
                new Category { Id = 3, Name = "Công nghệ", Description = "Sách lập trình, CNTT" }
            );

            // Seed dữ liệu mẫu cho Book
            builder.Entity<Book>().HasData(
                new Book { Id = 1, Title = "Clean Code", Author = "Robert C. Martin", Price = 120000, Stock = 50, CategoryId = 3, Description = "Viết code sạch" },
                new Book { Id = 2, Title = "Đắc Nhân Tâm", Author = "Dale Carnegie", Price = 85000, Stock = 100, CategoryId = 2, Description = "Nghệ thuật giao tiếp" },
                new Book { Id = 3, Title = "Nhà Giả Kim", Author = "Paulo Coelho", Price = 75000, Stock = 80, CategoryId = 1, Description = "Tiểu thuyết nổi tiếng" }
            
                );
            builder.Entity<Review>()
                .HasIndex(r => new { r.UserId, r.BookId })
                .IsUnique();
            // Wishlist: 1 user chỉ thêm 1 lần cho 1 cuốn
            builder.Entity<WishlistItem>()
                .HasIndex(w => new { w.UserId, w.BookId })
                .IsUnique();

            // UserProfile: 1 user có 1 profile
            builder.Entity<UserProfile>()
                .HasIndex(p => p.UserId)
                .IsUnique();
        }
    }
}