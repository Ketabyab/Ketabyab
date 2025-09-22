using Ketabyab.Models.Entities;
using Ketabyab.Models.ViewModels;
using Ketabyab.Repositories;
using Ketabyab.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ketabyab.Controllers
{
    public class BookSearchController : Controller
    {
        private readonly OpenLibraryService _openLibraryService;
        private readonly BookRepository _bookRepository;

        public BookSearchController(OpenLibraryService openLibraryService, BookRepository bookRepository)
        {
            _openLibraryService = openLibraryService;
            _bookRepository = bookRepository;
        }

        // ------------------------
        // جستجوی کتاب‌ها
        // ------------------------
        public async Task<IActionResult> Index(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return View(new List<BookViewModel>());

            var apiBooks = await _openLibraryService.SearchBooksAsync(query);

            var savedBooks = new List<Book>();
            foreach (var apiBook in apiBooks)
            {
                var dbBook = await _bookRepository.GetOrCreateFromSearchResultAsync(apiBook);
                if (dbBook != null)
                    savedBooks.Add(dbBook);
            }

            var model = savedBooks.Select(b => new BookViewModel
            {
                OpenLibraryId = b.OpenLibraryId,
                Title = b.Title ?? "بدون عنوان",
                AuthorName = b.Author?.Name ?? "نامشخص",
                PublisherName = b.Publisher?.Name ?? "نامشخص",
                CoverImage = string.IsNullOrEmpty(b.CoverImage)
                    ? "/assets/placeholder-cover.jpg"
                    : b.CoverImage
            }).ToList();

            return View(model);
        }

        // ------------------------
        // جزئیات کتاب
        // ------------------------
        public async Task<IActionResult> Details(string workKey)
        {
            if (string.IsNullOrWhiteSpace(workKey))
                return NotFound();

            // نرمال‌سازی کلید (با یا بدون /works/)
            var cleanKey = workKey.Replace("/works/", "").Trim();

            // گرفتن از DB
            var book = await _bookRepository.GetByOpenLibraryIdAsync(cleanKey);
            if (book == null)
            {
                // اگه توی DB نبود، مستقیم از API می‌گیریم و ذخیره می‌کنیم
                book = await _bookRepository.EnrichFromWorkKeyAsync(cleanKey);
                if (book == null) return NotFound();
            }
            else
            {
                // اگه توی DB بود ولی ناقص بود → تکمیلش کنیم
                if (string.IsNullOrEmpty(book.Description) ||
                    book.BookSubjects == null || !book.BookSubjects.Any())
                {
                    var enriched = await _bookRepository.EnrichFromWorkKeyAsync(cleanKey);
                    if (enriched != null) book = enriched;
                }
            }

            var model = new BookDetailsViewModel
            {
                Id = book.Id,
                OpenLibraryId = book.OpenLibraryId,
                Title = book.Title ?? "بدون عنوان",
                Description = !string.IsNullOrEmpty(book.Description)
                    ? book.Description
                    : "توضیحاتی موجود نیست.",
                CoverImage = string.IsNullOrEmpty(book.CoverImage)
                    ? "/assets/placeholder-cover.jpg"
                    : book.CoverImage,
                AuthorName = book.Author?.Name ?? "نامشخص",
                PublisherName = book.Publisher?.Name ?? "نامشخص",
                AuthorOpenLibraryId = string.IsNullOrWhiteSpace(book.Author?.OpenLibraryId)
                ? null
                : book.Author.OpenLibraryId.Replace("/authors/", "").Trim(),
                Subjects = book.BookSubjects != null
                    ? book.BookSubjects
                        .Where(s => s.Subject != null && !string.IsNullOrEmpty(s.Subject.Title))
                        .Select(s => s.Subject.Title)
                        .ToList()
                    : new List<string>()
            };

            // 🟢 اضافه کردن کامنت‌ها
            var comments = await _bookRepository.GetCommentsByBookIdAsync(book.Id);
            model.Comments = comments.Select(c => new CommentViewModel
            {
                Id = c.Id,
                UserId = c.UserId,
                UserName = c.User?.FullName ?? "کاربر",
                Text = c.Text,
                CreatedAt = c.CreatedAt
            }).ToList();

            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            ViewBag.CurrentUserId = sessionUserId;
            if (sessionUserId.HasValue)
            {
                var currentUser = await _bookRepository.GetUserByIdAsync(sessionUserId.Value);
                ViewBag.CurrentUserRole = currentUser?.Role ?? "User";
            }
            else
            {
                ViewBag.CurrentUserRole = null;
            }

            return View(model);
        }

        // ------------------------
        // جزئیات نویسنده
        // ------------------------
        public async Task<IActionResult> Author(string authorKey)
        {
            if (string.IsNullOrWhiteSpace(authorKey)) return NotFound();

            // 1. از سرویس OpenLibrary اطلاعات نویسنده رو بگیر
            var author = await _openLibraryService.GetAuthorDetailsAsync(authorKey);
            if (author == null) return NotFound();

            // 2. ذخیره یا بروز‌رسانی در دیتابیس
            var savedAuthor = await _bookRepository.UpsertAuthorAsync(author);

            // 3. لیست آثار نویسنده (اختیاری: از API بگیریم و در ویو نمایش بدیم)
            var works = await _openLibraryService.GetAuthorWorksAsync(authorKey, 20);

            // پروجکت به ویومدل
            var model = new AuthorViewModel
            {
                OpenLibraryId = savedAuthor.OpenLibraryId,
                Name = savedAuthor.Name ?? author.Name ?? "نامشخص",
                Bio = savedAuthor.Bio ?? author.Bio,
                BirthDate = savedAuthor.BirthDate ?? author.BirthDate,
                DeathDate = savedAuthor.DeathDate ?? author.DeathDate,
                WorkCount = savedAuthor.WorkCount ?? author.WorkCount,
                TopWork = savedAuthor.TopWork ?? author.TopWork,
                TopSubjects = (savedAuthor.TopSubjects ?? author.TopSubjects)?.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList() ?? new List<string>(),
                Works = works.Select(w => new BookListItemViewModel
                {
                    Title = w.Title,
                    OpenLibraryId = w.OpenLibraryId,
                    CoverImage = w.CoverImage ?? "/assets/placeholder-cover.jpg"
                }).ToList()
            };

            return View("~/Views/BookSearch/Author.cshtml", model);
        }

        // ------------------------
        // کتاب‌های یک موضوع
        // ------------------------
        public async Task<IActionResult> Subject(string subject, int limit = 20)
        {
            if (string.IsNullOrWhiteSpace(subject))
                return NotFound();

            // چند Subject جداشده با کاما
            var subjects = subject.Split(',', StringSplitOptions.RemoveEmptyEntries);

            var allBooks = new List<Book>();

            foreach (var s in subjects)
            {
                var books = await _bookRepository.GetBooksBySubjectAsync(s.Trim(), limit);
                allBooks.AddRange(books);
            }

            // حذف تکراری‌ها بر اساس OpenLibraryId
            allBooks = allBooks.GroupBy(b => b.OpenLibraryId).Select(g => g.First()).ToList();

            var subjectMap = new Dictionary<string, string>
{
    { "Novel", "رمان" },
    { "Poetry", "هنر" },
    { "Philosophy", "فلسفه" },
    { "Psychology", "روان‌شناسی" },
    { "History", "تاریخی" },
    { "Science", "علمی" }
};

            // نمایش اسم اولین Subject در صفحه
            var mainSubject = subjects.FirstOrDefault() ?? "";
            var displayName = subjectMap.ContainsKey(mainSubject) ? subjectMap[mainSubject] : mainSubject;

            var model = new SubjectBooksViewModel
            {
                Subject = displayName,
                Books = allBooks.Select(b => new BookViewModel
                {
                    OpenLibraryId = b.OpenLibraryId,
                    Title = b.Title ?? "بدون عنوان",
                    AuthorName = b.Author?.Name ?? "نامشخص",
                    PublisherName = b.Publisher?.Name ?? "نامشخص",
                    CoverImage = string.IsNullOrEmpty(b.CoverImage)
                        ? "/assets/placeholder-cover.jpg"
                        : b.CoverImage
                }).ToList()
            };

            return View(model);
        }
    }
}
