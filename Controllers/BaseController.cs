using BookStoreApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;

namespace BookStoreApp.Controllers
{
    /// <summary>
    /// BaseController — Tất cả controllers User kế thừa class này.
    /// Mục đích: tự động tính số lượng giỏ hàng và truyền vào ViewBag.CartCount
    /// để Navbar hiển thị badge giỏ hàng mà không cần code lặp lại ở mọi action.
    /// </summary>
    public class BaseController : Controller
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Đếm tổng số sản phẩm trong giỏ hàng từ Session
            var json = HttpContext.Session.GetString("Cart");
            if (!string.IsNullOrEmpty(json))
            {
                var cart = JsonSerializer.Deserialize<List<CartItem>>(json);
                ViewBag.CartCount = cart?.Sum(c => c.Quantity) ?? 0;
            }
            else
            {
                ViewBag.CartCount = 0;
            }
            base.OnActionExecuting(context);
        }
    }
}
