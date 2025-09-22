namespace Ketabyab.Models.ViewModels
{
    public class SubjectBooksViewModel
    {
        public string? Subject { get; set; }
        public List<BookViewModel> Books { get; set; } = new();
    }
}
