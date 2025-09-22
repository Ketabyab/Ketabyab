using System.ComponentModel.DataAnnotations;

namespace Ketabyab.Models.Entities
{
    public class Subject
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string? Title { get; set; }

        // ارتباط با کتاب‌ها
        public ICollection<BookSubjects> BookSubjects { get; set; } = new List<BookSubjects>();
    }
}
