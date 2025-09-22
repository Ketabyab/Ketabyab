using System;
using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class Comment
    {
        public int Id { get; set; }

        // FK به کتاب
        public int BookId { get; set; }
        public Book? Book { get; set; }

        // FK به کاربر
        public int UserId { get; set; }
        public User? User { get; set; }

        [Required, StringLength(1000)]
        public string Text { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
