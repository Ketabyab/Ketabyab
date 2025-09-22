using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components.Forms;

namespace Ketabyab.Models.Entities
{
    public class Book
    {
        public int Id { get; set; }

        [StringLength(50)]
        public string? OpenLibraryId { get; set; } // مثال: OL12345W

        [Required, StringLength(300)]
        public string? Title { get; set; }

        public string? Description { get; set; }

        public int? PageCount { get; set; }
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }

        public string? CoverImage { get; set; }

        // ارتباط با نویسنده
        public int? AuthorId { get; set; }
        public Author? Author { get; set; }

        // ارتباط با ناشر
        public int? PublisherId { get; set; }
        public Publisher? Publisher { get; set; }

        // ارتباط با موضوعات
        public ICollection<BookSubjects> BookSubjects { get; set; } = new List<BookSubjects>();

        // ارتباط با ادیشن‌ها
        public ICollection<Edition> Editions { get; set; } = new List<Edition>();

        // علاقه‌مندی‌ها
        public ICollection<FavoriteBook> FavoriteBooks { get; set; } = new List<FavoriteBook>();

        // ارتباط با کامنت‌ها
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();

    }
}
