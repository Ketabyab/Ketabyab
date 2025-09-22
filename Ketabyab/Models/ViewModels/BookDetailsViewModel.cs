namespace Ketabyab.Models.ViewModels
{
    public class BookDetailsViewModel
    {
        public int Id { get; set; }
        public string? OpenLibraryId { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string AuthorName { get; set; } = "";
        public string? AuthorOpenLibraryId { get; set; }
        public string PublisherName { get; set; } = "";
        public int PageCount { get; set; }
        public int PublicationYear { get; set; }
        public List<string> Subjects { get; set; } = new();
        public double AverageRating { get; set; }
        public int UserRating { get; set; }

        public string CoverImage { get; set; } = "/assets/placeholder-cover.jpg";
        public List<CommentViewModel> Comments { get; set; } = new();
    }
}
