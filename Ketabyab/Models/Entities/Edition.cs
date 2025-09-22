using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class Edition
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string? EditionKey { get; set; } // OL1234567M

        [StringLength(20)]
        public string? ISBN10 { get; set; }

        [StringLength(20)]
        public string? ISBN13 { get; set; }

        public int? NumberOfPages { get; set; }

        [StringLength(50)]
        public string? PublishDate { get; set; }

        [StringLength(200)]
        public string? PublisherName { get; set; }

        public string? CoverUrl { get; set; }

        // ارتباط با کتاب
        public int BookId { get; set; }
        public Book? Book { get; set; }
    }
}
