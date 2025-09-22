using System.Text.Json;

namespace Ketabyab.Models.ApiModels
{
    public class OpenLibrarySearchResult
    {
        public List<OpenLibraryBookDto>? Docs { get; set; }
    }

    public class OpenLibraryBookDto
    {
        public string? Title { get; set; }
        public List<string>? AuthorName { get; set; }
        public List<string>? Publisher { get; set; }
        public int? FirstPublishYear { get; set; }
        public int? NumberOfPagesMedian { get; set; }
        public int? CoverI { get; set; }
        public JsonElement? FirstSentence { get; set; }
    }
}
