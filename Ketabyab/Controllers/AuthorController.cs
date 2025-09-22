using Ketabyab.Models.ViewModels;
using Ketabyab.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ketabyab.Controllers
{
    public class AuthorController : Controller
    {
        private readonly OpenLibraryService _openLibrary; // همون سرویسی که متدهای API داخلشه

        public AuthorController(OpenLibraryService openLibrary)
        {
            _openLibrary = openLibrary;
        }

        // GET: /Author/Details/{id}

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            // گرفتن اطلاعات نویسنده
            var author = await _openLibrary.GetAuthorDetailsAsync(id);
            if (author == null)
                return NotFound();

            // گرفتن آثار نویسنده
            var works = await _openLibrary.GetAuthorWorksAsync(id, 50);

            var vm = new AuthorViewModel
            {
                OpenLibraryId = author.OpenLibraryId,
                Name = author.Name ?? "",
                Bio = author.Bio,
                BirthDate = author.BirthDate,
                DeathDate = author.DeathDate,
                WorkCount = author.WorkCount,
                TopWork = author.TopWork,
                TopSubjects = string.IsNullOrEmpty(author.TopSubjects)
                                ? new List<string>()
                                : author.TopSubjects.Split(',').ToList(),
                Works = works.Select(b => new BookListItemViewModel
                {
                    Title = b.Title,
                    CoverImage = string.IsNullOrEmpty(b.CoverImage) ? "/assets/placeholder-cover.jpg" : b.CoverImage,
                    OpenLibraryId = b.OpenLibraryId
                }).ToList()
            };

            return View(vm);
        }
    }
}
