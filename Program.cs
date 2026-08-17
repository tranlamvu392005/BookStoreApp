using BookStoreApp.Data;
using BookStoreApp.Models;
using BookStoreApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// ── 1. Database ──
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── 2. Identity với Roles ──
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// ── 3. Session cho giỏ hàng ──
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ── 4. MVC + Areas ──
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<IEmailService, EmailService>();

// ── 5. Đăng ký Services (DI) ──
// Có thể thêm IBookService, IOrderService, v.v. ở đây nếu cần

var app = builder.Build();

// ── 6. Seed database: Roles + Admin user + Dữ liệu mẫu ──
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    // Chạy migration tự động (hoặc dùng Update-Database)
    await db.Database.MigrateAsync();

    // Tạo roles
    foreach (var role in new[] { "Admin", "User" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Tạo tài khoản Admin mặc định
    const string adminEmail = "admin@bookstore.com";
    const string adminPass = "Admin@123";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(adminUser, adminPass);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(adminUser, "Admin");
    }

    // Gán role User cho các tài khoản chưa có role
    foreach (var user in userManager.Users.ToList())
    {
        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
            await userManager.AddToRoleAsync(user, "User");
    }
}

// ── 7. Middleware pipeline ──
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Session phải đặt TRƯỚC Authentication
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

// ── 8. Middleware đếm giỏ hàng (truyền vào ViewBag cho mọi trang) ──
// Cách làm: dùng Action Filter hoặc BaseController
// Đơn giản nhất: thêm vào đây
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var cartJson = context.Session.GetString("Cart");
        if (!string.IsNullOrEmpty(cartJson))
        {
            var cart = JsonSerializer.Deserialize<List<CartItem>>(cartJson);
            context.Items["CartCount"] = cart?.Sum(c => c.Quantity) ?? 0;
        }
    }
    await next();
});

// ── 9. Routes ──
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
