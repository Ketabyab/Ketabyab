namespace Ketabyab.Models.ViewModels
{
    // ویومدل برای کتاب در نتایج جستجو
    public class BookViewModel
    {
        public string? OpenLibraryId { get; set; }
        public string? Title { get; set; }
        public string? AuthorName { get; set; }
        public string? PublisherName { get; set; }
        public string? CoverImage { get; set; }
    }
}
