using System.ComponentModel.DataAnnotations;

namespace BookStoreApp.Models
{
    /// <summary>Thông tin cá nhân mở rộng của user</summary>
    public class UserProfile
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;

        [Display(Name = "Họ và tên")]
        public string? FullName { get; set; }

        [Display(Name = "Số điện thoại")]
        public string? Phone { get; set; }

        [Display(Name = "Ngày sinh")]
        public DateTime? BirthDate { get; set; }

        [Display(Name = "Địa chỉ mặc định")]
        public string? DefaultAddress { get; set; }

        [Display(Name = "Thành phố")]
        public string? City { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
