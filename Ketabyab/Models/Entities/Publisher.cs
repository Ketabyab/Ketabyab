using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class Publisher
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string? Name { get; set; }

        // 📌 برای نگه داشتن آی‌دی OpenLibrary
        public string? OpenLibraryId { get; set; }

        public ICollection<Book>? Books { get; set; }
    }
}
