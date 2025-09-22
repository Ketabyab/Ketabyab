using Ketabyab.Models.Entities;
using Ketabyab.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Controllers
{
    public class OpenLibraryController : Controller
    {
        private readonly BookRepository _bookRepository;

        public OpenLibraryController(BookRepository bookRepository)
        {
            _bookRepository = bookRepository;
        }

        // 📌 1. جستجوی کتاب‌ها
        [HttpGet]
        public async Task<IActionResult> Index(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return View(new List<Book>());

            // ابتدا از سرویس جستجو می‌کنیم
            var searchResults = await _bookRepository
                .SearchAndCacheBooksAsync(query, 20); // 🔹 متدی که کتاب‌ها رو میاره و اگر لازم بود ذخیره می‌کنه

            return View(searchResults);
        }

        // 📌 2. جزئیات کتاب
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            // ابتدا از DB می‌گیریم
            var book = await _bookRepository.GetByOpenLibraryIdAsync(id);
            if (book == null)
                return NotFound();

            // enrich می‌کنیم (یعنی اطلاعات کامل‌تر از API)
            book = await _bookRepository.EnrichFromWorkKeyAsync(id);

            return View(book);
        }

        // 📌 3. جزئیات نویسنده
        [HttpGet]
        public async Task<IActionResult> Author(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            Author? author;

            // بررسی می‌کنیم آیا id یک عدد صحیح است
            if (int.TryParse(id, out int authorId))
            {
                author = await _bookRepository.GetAuthorByIdAsync(authorId);
            }
            else
            {
                // اگر عدد نبود، فرض می‌کنیم OpenLibraryId است
                author = await _bookRepository.GetAuthorByOpenLibraryIdAsync(id);
            }

            if (author == null)
                return NotFound();

            return View(author);
        }

        // 📌 4. لیست کتاب‌های یک موضوع
        [HttpGet]
        public async Task<IActionResult> Subject(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
                return View(new List<Book>());

            var books = await _bookRepository.GetBooksBySubjectAsync(subject);
            return View(books);
        }
    }
}
