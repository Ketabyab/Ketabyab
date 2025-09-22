using Ketabyab.Models.DatabaseContext;
using Ketabyab.Models.Entities;
using Ketabyab.Models.ViewModels;
using Ketabyab.Repositories;
using Ketabyab.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Controllers
{
    public class BooksController : Controller
    {
        private readonly BookRepository _repository;
        private readonly OpenLibraryService _service;

        public BooksController(BookRepository repository, OpenLibraryService service)
        {
            _repository = repository;
            _service = service;

        }

        // صفحه جستجو (پیشرفته)
        [HttpGet]
        public async Task<IActionResult> Index(
            string? title,
            int? authorId,
            int? publisherId,
            int? subjectId,
            string? language,
            string? orderBy,
            int? minPages,
            int? maxPages)
        {
            // پر کردن SelectList ها (برای فرم)
            var authors = await _repository.GetAllAuthorsAsync();
            var publishers = await _repository.GetAllPublishersAsync();
            var subjects = await _repository.GetAllSubjectsAsync();
            var languages = await _repository.GetLanguagesAsync();

            // مقدار پیش‌فرض بازه صفحات
            int minPagesRange = 0;
            int maxPagesRange = 2000;

            try
            {
                var pagesQuery = _repository.QueryBooks()
                    .Where(b => b.PageCount.HasValue)
                    .Select(b => b.PageCount!.Value);

                if (await pagesQuery.AnyAsync())
                {
                    minPagesRange = await pagesQuery.MinAsync();
                    maxPagesRange = await pagesQuery.MaxAsync();
                }
            }
            catch
            {
                minPagesRange = 0;
                maxPagesRange = 2000;
            }

            ViewBag.MinPagesRange = minPagesRange;
            ViewBag.MaxPagesRange = maxPagesRange;

            // 🟢 استفاده از IQueryable
            var query = _repository.QueryBooks();

            // اعمال فیلترها
            if (!string.IsNullOrWhiteSpace(title))
                query = query.Where(b => b.Title.Contains(title));

            if (authorId.HasValue)
                query = query.Where(b => b.AuthorId == authorId.Value);

            if (publisherId.HasValue)
                query = query.Where(b => b.PublisherId == publisherId.Value);

            if (subjectId.HasValue)
                query = query.Where(b => b.BookSubjects.Any(bs => bs.SubjectId == subjectId.Value));

            if (!string.IsNullOrWhiteSpace(language))
            {
                var normalized = language.Trim().ToLower();
                query = query.Where(b => b.Language != null && b.Language.ToLower() == normalized);
            }

            if (minPages.HasValue)
                query = query.Where(b => b.PageCount >= minPages.Value);

            if (maxPages.HasValue)
                query = query.Where(b => b.PageCount <= maxPages.Value);

            query = orderBy switch
            {
                "newest" => query.OrderByDescending(b => b.PublicationYear),
                "shortest" => query.OrderBy(b => b.PageCount),
                _ => query.OrderByDescending(b => b.Id)
            };

            // اجرای کوئری
            var books = await query.Select(b => new BookListItemViewModel
            {
                Id = b.Id,
                Title = b.Title,
                AuthorName = b.Author != null ? b.Author.Name : "نامشخص",
                PublisherName = b.Publisher != null ? b.Publisher.Name : "نامشخص",
                PageCount = b.PageCount ?? 0,
                PublicationYear = b.PublicationYear ?? 0,
                Subjects = b.BookSubjects.Select(bs => bs.Subject.Title).ToList(),
                CoverImage = !string.IsNullOrEmpty(b.CoverImage) ? b.CoverImage : "/assets/placeholder-cover.jpg",
                OpenLibraryId = b.OpenLibraryId
            }).ToListAsync();

            var vm = new BookSearchViewModel
            {
                Title = title,
                AuthorId = authorId,
                PublisherId = publisherId,
                SubjectId = subjectId,
                Language = language,
                OrderBy = orderBy,
                MinPages = minPages ?? minPagesRange,
                MaxPages = maxPages ?? maxPagesRange,
                Authors = new SelectList(authors, "Id", "Name", authorId),
                Publishers = new SelectList(publishers, "Id", "Name", publisherId),
                Subjects = new SelectList(subjects, "Id", "Title", subjectId),
                Results = books
            };

            ViewBag.Languages = new SelectList(languages, language);

            // 🟢 اضافه کردن علاقه‌مندی‌های کاربر
            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            if (sessionUserId != null)
            {
                var favoriteBookIds = await _repository.GetFavoriteBookIdsByUserAsync(sessionUserId.Value);
                ViewBag.FavoriteBookIds = favoriteBookIds;

            }
            else
            {
                ViewBag.FavoriteBookIds = new List<int>();
            }

            return View(vm);
        }

        // صفحه جزئیات
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var book = await _repository.GetByIdAsync(id);
            if (book == null)
                return NotFound();

            if (string.IsNullOrEmpty(book.Description) || !book.BookSubjects.Any())
            {
                book = await _repository.EnrichFromWorkKeyAsync(book.OpenLibraryId ?? "");
            }

            if (book == null)
                return NotFound();

            // 🟢 اضافه کردن میانگین امتیاز و امتیاز کاربر
            double avgRating = await _repository.GetAverageRatingAsync(book.Id);

            int userRating = 0;
            var sessionUserId1 = HttpContext.Session.GetInt32("UserId");
            if (sessionUserId1 != null)
            {
                userRating = await _repository.GetUserRatingAsync(book.Id, sessionUserId1.Value);
            }


            var vm = new BookDetailsViewModel
            {
                Id = book.Id,
                OpenLibraryId = book.OpenLibraryId,
                Title = book.Title ?? "عنوان نامشخص",
                Description = book.Description,
                AuthorName = book.Author?.Name ?? "نامشخص",
                PublisherName = book.Publisher?.Name ?? "نامشخص",
                PageCount = book.PageCount ?? 0,
                PublicationYear = book.PublicationYear ?? 0,
                Subjects = book.BookSubjects.Select(bs => bs.Subject.Title).ToList(),
                CoverImage = !string.IsNullOrEmpty(book.CoverImage) ? book.CoverImage : "/images/no-cover.png",
                AuthorOpenLibraryId = string.IsNullOrWhiteSpace(book.Author?.OpenLibraryId)
                    ? null
                    : book.Author.OpenLibraryId.Replace("/authors/", "").Trim(),

                AverageRating = avgRating,
                UserRating = userRating
            };

            // گرفتن کامنت‌ها
            var comments = await _repository.GetCommentsByBookIdAsync(book.Id);

            vm.Comments = comments.Select(c => new CommentViewModel
            {
                Id = c.Id,
                UserId = c.UserId,
                UserName = c.User?.FullName ?? "کاربر",
                Text = c.Text,
                CreatedAt = c.CreatedAt
            }).ToList();

            // ارسال اطلاعات کاربر جاری برای View (برای نشان دادن دکمه حذف/فرم)
            var sessionUserId = HttpContext.Session.GetInt32("UserId");
            ViewBag.CurrentUserId = sessionUserId;
            if (sessionUserId.HasValue)
            {
                var currentUser = await _repository.GetUserByIdAsync(sessionUserId.Value);
                ViewBag.CurrentUserRole = currentUser?.Role ?? "User";
            }
            else
            {
                ViewBag.CurrentUserRole = null;
            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Rate(int bookId, int rating)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
                return Unauthorized(); // یا Redirect به صفحه Login

            // بررسی اینکه کاربر قبلا امتیاز داده
            var existingRating = await _repository.GetUserRatingAsync(bookId, userId.Value);
            if (existingRating > 0)
                return BadRequest("شما قبلا به این کتاب امتیاز داده‌اید.");

            // اضافه کردن امتیاز
            await _repository.AddOrUpdateRatingAsync(bookId, userId.Value, rating);

            // محاسبه میانگین جدید
            var avg = await _repository.GetAverageRatingAsync(bookId);

            return Json(new { success = true, averageRating = avg });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int bookId, string text)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                // اگر درخواست AJAX است، JSON با redirect برگردان؛ در غیر این‌صورت Redirect
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, redirect = Url.Action("Login", "Account", new { returnUrl = Url.Action("Details", "Books", new { id = bookId }) }) });

                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Books", new { id = bookId }) });
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                // ساده: بازگشت به صفحه جزئیات با پیام خطا (می‌تونی TempData برای پیام استفاده کنی)
                TempData["CommentError"] = "متن نظر نمی‌تواند خالی باشد.";
                return RedirectToAction("Details", new { id = bookId });
            }

            await _repository.AddCommentAsync(bookId, userId.Value, text.Trim());
            return RedirectToAction("Details", new { id = bookId });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id, int bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Books", new { id = bookId }) });

            var currentUser = await _repository.GetUserByIdAsync(userId.Value);
            var isAdmin = currentUser != null && currentUser.Role == "Admin";

            var success = await _repository.DeleteCommentAsync(id, userId.Value, isAdmin);
            if (!success)
                return Forbid();

            return RedirectToAction("Details", new { id = bookId });
        }


    }
}
