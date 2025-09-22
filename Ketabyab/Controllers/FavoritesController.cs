using Ketabyab.Models.DatabaseContext;
using Ketabyab.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Controllers
{
    public class FavoritesController : Controller
    {
        private readonly MyDbContext _context;

        public FavoritesController(MyDbContext context)
        {
            _context = context;
        }

        // لیست علاقه‌مندی‌های کاربر
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            var favorites = await _context.FavoriteBooks
                .Where(f => f.UserId == userId)
                .Include(f => f.Book)
                    .ThenInclude(b => b.Author)
                .Include(f => f.Book)
                    .ThenInclude(b => b.Publisher)
                .ToListAsync();

            return View(favorites);
        }

        // افزودن به علاقه‌مندی‌ها
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add([FromForm] string bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { redirect = Url.Action("Login", "Account") });

                return RedirectToAction("Login", "Account");
            }

            // پیدا کردن کتاب (Id داخلی یا OpenLibraryId)
            Book? book = null;
            if (int.TryParse(bookId, out int parsedId))
                book = await _context.Books.FindAsync(parsedId);
            else
            {
                var cleanKey = bookId?.Replace("/works/", "").Trim();
                if (!string.IsNullOrEmpty(cleanKey))
                    book = await _context.Books.FirstOrDefaultAsync(b => b.OpenLibraryId == cleanKey);
            }

            if (book == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "کتاب یافت نشد." });

                return NotFound();
            }

            // بررسی وجود قبلی
            bool exists = await _context.FavoriteBooks.AnyAsync(f => f.UserId == userId && f.BookId == book.Id);
            if (!exists)
            {
                _context.FavoriteBooks.Add(new FavoriteBook
                {
                    UserId = userId.Value,
                    BookId = book.Id
                });
                await _context.SaveChangesAsync();
            }

            // پاسخ برای AJAX
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true, isFavorite = true, bookId = book.Id });

            return RedirectToAction("Details", "Books", new { id = book.Id });
        }

        // حذف از علاقه‌مندی‌ها
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove([FromForm] string bookId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { redirect = Url.Action("Login", "Account") });

                return RedirectToAction("Login", "Account");
            }

            // پیدا کردن کتاب
            Book? book = null;
            if (int.TryParse(bookId, out int parsedId))
                book = await _context.Books.FindAsync(parsedId);
            else
            {
                var cleanKey = bookId?.Replace("/works/", "").Trim();
                if (!string.IsNullOrEmpty(cleanKey))
                    book = await _context.Books.FirstOrDefaultAsync(b => b.OpenLibraryId == cleanKey);
            }

            if (book == null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = "کتاب یافت نشد." });

                return NotFound();
            }

            // حذف رکورد علاقه‌مندی
            var fav = await _context.FavoriteBooks.FirstOrDefaultAsync(f => f.UserId == userId && f.BookId == book.Id);
            if (fav != null)
            {
                _context.FavoriteBooks.Remove(fav);
                await _context.SaveChangesAsync();
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true, isFavorite = false, bookId = book.Id });

            return RedirectToAction("Index");
        }
    }
}
