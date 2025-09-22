using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class Author
    {
        public int Id { get; set; }

        [StringLength(50)]
        public string? OpenLibraryId { get; set; }

        [Required, StringLength(200)]
        public string? Name { get; set; }

        public string? Bio { get; set; }

        [StringLength(50)]
        public string? BirthDate { get; set; }

        [StringLength(50)]
        public string? DeathDate { get; set; }

        [StringLength(1000)]
        public string? AlternateNames { get; set; }

        [StringLength(500)]
        public string? TopWork { get; set; }

        public int? WorkCount { get; set; }

        [StringLength(1000)]
        public string? TopSubjects { get; set; }

        public string? PhotoUrl { get; set; }

        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
