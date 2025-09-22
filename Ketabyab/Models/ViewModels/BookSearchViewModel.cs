using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ketabyab.Models.ViewModels
{
    public class BookSearchViewModel
    {
        // فیلترهای جستجو
        public string? Title { get; set; }
        public int? AuthorId { get; set; }
        public int? PublisherId { get; set; }
        public int? SubjectId { get; set; }
        public string? Language { get; set; }
        public string? OrderBy { get; set; }
        public int MinPages { get; set; } = 0;
        public int MaxPages { get; set; } = 2000;

        // DropDown ها
        public SelectList? Authors { get; set; }
        public SelectList? Publishers { get; set; }
        public SelectList? Subjects { get; set; }

        // نتایج
        public List<BookListItemViewModel> Results { get; set; } = new();
    }
}
