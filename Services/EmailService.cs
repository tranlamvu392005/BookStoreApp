using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Configuration;

namespace BookStoreApp.Services
{
    /// <summary>
    /// IEmailService — interface gửi email (Observer Pattern dùng service này)
    /// </summary>
    public interface IEmailService
    {
        Task SendOrderConfirmationAsync(string toEmail, string toName, int orderId, decimal total);
        Task SendOrderStatusUpdateAsync(string toEmail, string toName, int orderId, string status);
        Task SendWelcomeEmailAsync(string toEmail, string toName);
    }

    /// <summary>
    /// EmailService — gửi email thật qua SMTP (Gmail / SMTP2GO / Mailtrap)
    /// Cấu hình trong appsettings.json → "EmailSettings"
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        private async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            var settings = _config.GetSection("EmailSettings");
            var host = settings["Host"] ?? "smtp.gmail.com";
            var port = int.Parse(settings["Port"] ?? "587");
            var user = settings["UserName"] ?? "";
            var pass = settings["Password"] ?? "";
            var from = settings["From"] ?? user;
            var fromName = settings["FromName"] ?? "BookVerse";

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                // Chưa cấu hình SMTP → log ra console (Observer Pattern fallback)
                Console.WriteLine($"[EMAIL] Tới: {toEmail} | Tiêu đề: {subject}");
                Console.WriteLine($"[EMAIL] Nội dung (HTML đã bị bỏ tag): {System.Text.RegularExpressions.Regex.Replace(htmlBody, "<[^>]+>", "")}");
                return;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, from));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(host, port, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(user, pass);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }

        public async Task SendOrderConfirmationAsync(string toEmail, string toName, int orderId, decimal total)
        {
            var html = $@"
<!DOCTYPE html><html><body style='font-family:sans-serif;background:#f9f6f2;padding:24px'>
<div style='max-width:560px;margin:0 auto;background:#fff;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,0.08)'>
  <div style='background:#1A1410;padding:28px 32px;text-align:center'>
    <h1 style='color:#D4822A;font-family:Georgia,serif;font-size:24px;margin:0'>📚 BookVerse</h1>
  </div>
  <div style='padding:32px'>
    <h2 style='color:#1A1410;font-size:20px;margin-bottom:8px'>Xác nhận đơn hàng #{orderId}</h2>
    <p style='color:#8C7B6B;margin-bottom:20px'>Xin chào <strong>{toName}</strong>, cảm ơn bạn đã đặt hàng!</p>
    <div style='background:#FDF3E3;border-radius:12px;padding:20px;margin-bottom:20px'>
      <div style='display:flex;justify-content:space-between;margin-bottom:8px'>
        <span style='color:#8C7B6B'>Mã đơn hàng</span>
        <strong style='color:#1A1410'>#{orderId}</strong>
      </div>
      <div style='display:flex;justify-content:space-between'>
        <span style='color:#8C7B6B'>Tổng tiền</span>
        <strong style='color:#D4822A;font-size:18px'>{total:N0}đ</strong>
      </div>
    </div>
    <p style='color:#8C7B6B;font-size:14px'>🚚 Dự kiến giao hàng trong <strong>3-5 ngày làm việc</strong><br>
    📞 Hotline hỗ trợ: <strong>1900 1234</strong></p>
    <div style='text-align:center;margin-top:24px'>
      <a href='https://localhost:7095/Order/MyOrders' 
         style='background:#D4822A;color:#fff;text-decoration:none;padding:12px 28px;border-radius:10px;font-weight:700;font-size:15px'>
        Xem đơn hàng
      </a>
    </div>
  </div>
  <div style='background:#f9f6f2;padding:16px 32px;text-align:center'>
    <p style='color:#8C7B6B;font-size:12px;margin:0'>© 2024 BookVerse — Nhà sách online</p>
  </div>
</div>
</body></html>";

            await SendAsync(toEmail, toName, $"✅ Xác nhận đơn hàng #{orderId} - BookVerse", html);
        }

        public async Task SendOrderStatusUpdateAsync(string toEmail, string toName, int orderId, string status)
        {
            var statusVi = status switch
            {
                "Confirmed" => "✅ Đã xác nhận",
                "Shipped" => "🚚 Đang giao hàng",
                "Delivered" => "🎉 Giao hàng thành công",
                "Cancelled" => "❌ Đã hủy",
                _ => status
            };
            var html = $@"
<!DOCTYPE html><html><body style='font-family:sans-serif;background:#f9f6f2;padding:24px'>
<div style='max-width:560px;margin:0 auto;background:#fff;border-radius:16px;padding:32px'>
  <h1 style='color:#D4822A;font-family:Georgia,serif'>📚 BookVerse</h1>
  <h2 style='color:#1A1410'>Cập nhật đơn hàng #{orderId}</h2>
  <p>Xin chào <strong>{toName}</strong>,</p>
  <p>Đơn hàng <strong>#{orderId}</strong> của bạn đã được cập nhật:</p>
  <div style='background:#FDF3E3;border-radius:12px;padding:20px;margin:20px 0;text-align:center;font-size:20px;font-weight:700;color:#D4822A'>
    {statusVi}
  </div>
</div></body></html>";

            await SendAsync(toEmail, toName, $"Cập nhật đơn hàng #{orderId} - BookVerse", html);
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string toName)
        {
            var html = $@"
<!DOCTYPE html><html><body style='font-family:sans-serif;background:#f9f6f2;padding:24px'>
<div style='max-width:560px;margin:0 auto;background:#fff;border-radius:16px;padding:32px'>
  <h1 style='color:#D4822A;font-family:Georgia,serif;text-align:center'>📚 BookVerse</h1>
  <h2 style='color:#1A1410;text-align:center'>Chào mừng bạn đến với BookVerse!</h2>
  <p style='color:#8C7B6B;text-align:center'>Tài khoản của <strong>{toName}</strong> đã được tạo thành công.</p>
  <div style='text-align:center;margin-top:24px'>
    <a href='https://localhost:7095/Books' 
       style='background:#D4822A;color:#fff;text-decoration:none;padding:12px 28px;border-radius:10px;font-weight:700'>
      Khám phá sách ngay
    </a>
  </div>
</div></body></html>";

            await SendAsync(toEmail, toName, "🎉 Chào mừng đến với BookVerse!", html);
        }
    }
}
