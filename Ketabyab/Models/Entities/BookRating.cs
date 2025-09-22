using Ketabyab.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models
{
    public class BookRating
    {
        public int Id { get; set; }

        [Required]
        public int BookId { get; set; }   // به چه کتابی امتیاز داده شده

        [Required]
        public int UserId { get; set; } // کاربر امتیازدهنده

        [Range(1, 5)]
        public int Rating { get; set; }   // امتیاز (1 تا 5)

        // Navigation
        public Book Book { get; set; }
    }
}
