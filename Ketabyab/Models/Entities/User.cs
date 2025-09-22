using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string? FullName { get; set; }

        [Required, StringLength(100)]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        public string? PasswordHash { get; set; }  // هش پسورد ذخیره میشه نه خود پسورد

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // 📌 نقش کاربر (ادمین / کاربر عادی)
        public string Role { get; set; } = "User";

        // ارتباط با علاقه‌مندی‌ها
        public ICollection<FavoriteBook>? FavoriteBook { get; set; }
    }
}
