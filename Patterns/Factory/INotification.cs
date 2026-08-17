namespace BookStoreApp.Patterns.Factory
{
    /// <summary>
    /// FACTORY METHOD PATTERN
    /// Mục đích: Định nghĩa interface tạo object, nhưng để subclass quyết định class nào được tạo.
    /// Ứng dụng: Tạo các loại thông báo (Email/SMS) khi đặt hàng thành công.
    /// </summary>

    // Product interface — giao diện chung cho mọi loại thông báo
    public interface INotification
    {
        void Send(string recipient, string message);
        string NotificationType { get; }
    }

    // Concrete Product 1: Thông báo qua Email
    public class EmailNotification : INotification
    {
        public string NotificationType => "Email";

        public void Send(string recipient, string message)
        {
            // Thực tế sẽ dùng SmtpClient, ở đây demo bằng Console
            Console.WriteLine($"[EMAIL] Gửi tới {recipient}: {message}");
        }
    }

    // Concrete Product 2: Thông báo qua SMS
    public class SmsNotification : INotification
    {
        public string NotificationType => "SMS";

        public void Send(string recipient, string message)
        {
            Console.WriteLine($"[SMS] Gửi tới {recipient}: {message}");
        }
    }

    // Concrete Product 3: Thông báo In-App
    public class InAppNotification : INotification
    {
        public string NotificationType => "InApp";

        public void Send(string recipient, string message)
        {
            Console.WriteLine($"[IN-APP] Thông báo cho {recipient}: {message}");
        }
    }

    // Creator abstract — khai báo factory method
    public abstract class NotificationFactory
    {
        // Factory Method: subclass override để tạo loại notification cụ thể
        public abstract INotification CreateNotification();

        // Template method dùng factory method
        public void Notify(string recipient, string message)
        {
            var notification = CreateNotification();
            notification.Send(recipient, message);
        }
    }

    // Concrete Creator 1
    public class EmailNotificationFactory : NotificationFactory
    {
        public override INotification CreateNotification() => new EmailNotification();
    }

    // Concrete Creator 2
    public class SmsNotificationFactory : NotificationFactory
    {
        public override INotification CreateNotification() => new SmsNotification();
    }

    // Helper tĩnh để chọn factory theo loại
    public static class NotificationFactoryProvider
    {
        public static NotificationFactory GetFactory(string type) => type.ToLower() switch
        {
            "email" => new EmailNotificationFactory(),
            "sms" => new SmsNotificationFactory(),
            _ => new EmailNotificationFactory()
        };
    }
}