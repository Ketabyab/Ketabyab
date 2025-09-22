namespace Ketabyab.Models.ViewModels
{
    public class AuthorViewModel
    {
        public string? OpenLibraryId { get; set; }
        public string Name { get; set; } = "";
        public string? Bio { get; set; }
        public string? BirthDate { get; set; }
        public string? DeathDate { get; set; }
        public int? WorkCount { get; set; }
        public string? TopWork { get; set; }
        public string? PhotoUrl { get; set; }
        public List<string> TopSubjects { get; set; } = new();
        public List<BookListItemViewModel> Works { get; set; } = new();
    }
}
