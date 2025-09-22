namespace Ketabyab.Models.ViewModels
{
    public class BookListItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public string PublisherName { get; set; } = "";
        public int PageCount { get; set; }
        public int PublicationYear { get; set; }
        public List<string> Subjects { get; set; } = new();
        public string CoverImage { get; set; } = "/assets/placeholder-cover.jpg";
        public string? OpenLibraryId { get; set; }
    }
}
