using Ketabyab.Helpers;
using Ketabyab.Models;
using Ketabyab.Models.DatabaseContext;
using Ketabyab.Models.Entities;
using Ketabyab.Services;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Repositories
{
    public class BookRepository
    {
        private readonly MyDbContext _context;
        private readonly OpenLibraryService _openLibraryService;

        public BookRepository(MyDbContext context, OpenLibraryService openLibraryService)
        {
            _context = context;
            _openLibraryService = openLibraryService;
        }

        // 🟢 متد جدید: QueryBooks => بازگردانی IQueryable واقعی از EF Core
        public IQueryable<Book> QueryBooks()
        {
            return _context.Books
                .Include(b => b.Author)
                .Include(b => b.Publisher)
                .Include(b => b.BookSubjects).ThenInclude(bs => bs.Subject)
                .Include(b => b.Editions)
                .AsQueryable();
        }       

        // لیست نویسندگان
        public async Task<List<Author>> GetAllAuthorsAsync()
            => await _context.Authors.OrderBy(a => a.Name).ToListAsync();

        // لیست ناشران
        public async Task<List<Publisher>> GetAllPublishersAsync()
            => await _context.Publishers.OrderBy(p => p.Name).ToListAsync();

        // لیست موضوعات
        public async Task<List<Subject>> GetAllSubjectsAsync()
            => await _context.Subjects.OrderBy(s => s.Title).ToListAsync();

        // لیست زبان‌ها
        public async Task<List<string>> GetLanguagesAsync()
        {
            var codes = await _context.Books
                .Where(b => !string.IsNullOrWhiteSpace(b.Language))
                .Select(b => b.Language!.Trim())
                .Distinct()
                .ToListAsync();

            return codes
                .Select(code => LanguageHelper.GetLanguageName(code))
                .OrderBy(name => name)
                .ToList();
        }

        // گرفتن کتاب با Id داخلی
        public async Task<Book?> GetByIdAsync(int id)
        {
            return await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Publisher)
                .Include(b => b.BookSubjects).ThenInclude(bs => bs.Subject)
                .Include(b => b.Editions)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        // گرفتن کتاب با OpenLibrary WorkKey
        public async Task<Book?> GetByOpenLibraryIdAsync(string workKey)
        {
            if (string.IsNullOrWhiteSpace(workKey)) return null;
            workKey = workKey.Replace("/works/", "");
            return await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Publisher)
                .Include(b => b.Editions)
                .Include(b => b.BookSubjects).ThenInclude(bs => bs.Subject)
                .FirstOrDefaultAsync(b => b.OpenLibraryId == workKey);
        }

        // ذخیره یا پیدا کردن از Search result (از OpenLibraryService)
        public async Task<Book> GetOrCreateFromSearchResultAsync(Book apiBook)
        {
            if (apiBook == null) throw new ArgumentNullException(nameof(apiBook));

            var existing = await GetByOpenLibraryIdAsync(apiBook.OpenLibraryId ?? "");
            if (existing != null) return existing;

            // ------------------
            // نویسنده
            // ------------------
            Author? author = null;
            var authorName = apiBook.Author?.Name?.Trim();
            var authorOpenId = apiBook.Author?.OpenLibraryId?.Trim();
            if (!string.IsNullOrEmpty(authorName))
            {
                author = await _context.Authors.FirstOrDefaultAsync(a => a.Name.ToLower() == authorName.ToLower());
                if (author == null)
                {
                    author = new Author
                    {
                        Name = authorName,
                        OpenLibraryId = authorOpenId
                    };
                    _context.Authors.Add(author);
                    // ذخیره سریع تا Id داشته باشیم (ایمن و ساده)
                    await _context.SaveChangesAsync();
                }
                else if (string.IsNullOrEmpty(author.OpenLibraryId) && !string.IsNullOrEmpty(authorOpenId))
                {
                    author.OpenLibraryId = authorOpenId;
                    _context.Authors.Update(author);
                    await _context.SaveChangesAsync();
                }
            }

            // ------------------
            // ناشر
            // ------------------
            Publisher? publisher = null;
            var publisherName = apiBook.Publisher?.Name?.Trim();
            if (!string.IsNullOrEmpty(publisherName))
            {
                publisher = await _context.Publishers.FirstOrDefaultAsync(p => p.Name.ToLower() == publisherName.ToLower());
                if (publisher == null)
                {
                    publisher = new Publisher
                    {
                        Name = publisherName,
                        // OpenLibraryId معمولا در search.json نیست؛ اگر داشته باشی می‌تونی بگذاریش
                    };
                    _context.Publishers.Add(publisher);
                    await _context.SaveChangesAsync();
                }
            }

            // ------------------
            // کتاب جدید با فیلدهای پایه
            // ------------------
            var newBook = new Book
            {
                OpenLibraryId = apiBook.OpenLibraryId,
                Title = apiBook.Title,
                CoverImage = apiBook.CoverImage,
                PageCount = apiBook.PageCount,
                PublicationYear = apiBook.PublicationYear,
                Language = apiBook.Language,
                Author = author,
                Publisher = publisher,
                Editions = new List<Edition>()
            };

            // ادیشن‌ها (کلیدها) — حداقل EditionKey را ذخیره کن
            if (apiBook.Editions != null && apiBook.Editions.Any())
            {
                foreach (var ed in apiBook.Editions)
                {
                    if (!string.IsNullOrWhiteSpace(ed.EditionKey))
                    {
                        newBook.Editions.Add(new Edition
                        {
                            EditionKey = ed.EditionKey
                            // توضیع دیگر در EnrichFromWorkKeyAsync پر می‌شود
                        });
                    }
                }
            }

            _context.Books.Add(newBook);
            await _context.SaveChangesAsync();

            return newBook;
        }

        // تکمیل جزئیات کتاب (description, subjects, edition details, cover)
        public async Task<Book?> EnrichFromWorkKeyAsync(string workKey)
        {
            if (string.IsNullOrWhiteSpace(workKey)) return null;
            workKey = workKey.Replace("/works/", "");

            var book = await GetByOpenLibraryIdAsync(workKey);
            if (book == null) return null;

            // 1) Work details (description, subjects, cover)
            var (description, subjects, coverUrl) = await _openLibraryService.GetWorkDetailsAsync(workKey);
            if (!string.IsNullOrWhiteSpace(description)) book.Description = description;
            if (!string.IsNullOrWhiteSpace(coverUrl)) book.CoverImage = coverUrl;

            // 2) Subjects => ensure exist in DB and link
            foreach (var subj in subjects)
            {
                var st = subj?.Trim();
                if (string.IsNullOrEmpty(st)) continue;

                var subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Title.ToLower() == st.ToLower());
                if (subject == null)
                {
                    subject = new Subject { Title = st };
                    _context.Subjects.Add(subject);
                    await _context.SaveChangesAsync();
                }

                if (!book.BookSubjects.Any(bs => bs.SubjectId == subject.Id))
                {
                    book.BookSubjects.Add(new BookSubjects { Book = book, Subject = subject });
                }
            }

            // 3) Editions: از endpoint مخصوص work editions بگیر
            var editionKeys = await _openLibraryService.GetWorkEditionKeysAsync(workKey, limit: 20);

            // محدود کن تا تعداد درخواست زیاد نشه (مثلاً حداکثر 8 ادیشن)
            var toProcess = editionKeys.Distinct().Take(8).ToList();

            foreach (var ek in toProcess)
            {
                if (string.IsNullOrWhiteSpace(ek)) continue;
                // اگر قبلاً داریم از آن عبور کن
                if (book.Editions.Any(e => e.EditionKey == ek)) continue;

                var edDetails = await _openLibraryService.GetEditionDetailsAsync(ek);
                if (edDetails == null) continue;

                var editionEntity = new Edition
                {
                    EditionKey = ek,
                    ISBN10 = edDetails.ISBN10,
                    ISBN13 = edDetails.ISBN13,
                    NumberOfPages = edDetails.NumberOfPages,
                    PublishDate = edDetails.PublishDate,
                    PublisherName = edDetails.PublisherName,
                    CoverUrl = edDetails.CoverUrl,
                    Book = book
                };

                _context.Editions.Add(editionEntity);
                book.Editions.Add(editionEntity);

                // اگر کتاب PageCount نداشت، از اولین ادیشن که این مقدار را دارد پرش کن
                if (!book.PageCount.HasValue && edDetails.NumberOfPages.HasValue)
                {
                    book.PageCount = edDetails.NumberOfPages;
                }

                // اگر کتاب Publisher ندارد، از این ادیشن ایجاد یا استفاده کن
                if ((book.PublisherId == null || book.Publisher == null) && !string.IsNullOrWhiteSpace(edDetails.PublisherName))
                {
                    var pubName = edDetails.PublisherName.Trim();
                    var publisher = await _context.Publishers.FirstOrDefaultAsync(p => p.Name.ToLower() == pubName.ToLower());
                    if (publisher == null)
                    {
                        publisher = new Publisher { Name = pubName };
                        _context.Publishers.Add(publisher);
                        await _context.SaveChangesAsync();
                    }

                    book.Publisher = publisher;
                    book.PublisherId = publisher.Id;
                }
            }

            await _context.SaveChangesAsync();
            return book;
        }

        // جستجو و ذخیره/کش نتایج
        public async Task<List<Book>> SearchAndCacheBooksAsync(string query, int limit = 20)
        {
            var apiBooks = await _openLibraryService.SearchBooksAsync(query, limit);
            var results = new List<Book>();

            foreach (var apiBook in apiBooks)
            {
                var dbBook = await GetOrCreateFromSearchResultAsync(apiBook);

                // 🟢 بعد از ساخت/بازیابی، جزئیات کامل رو هم پر کن
                if (!string.IsNullOrEmpty(dbBook.OpenLibraryId))
                    await EnrichFromWorkKeyAsync(dbBook.OpenLibraryId);

                results.Add(dbBook);
            }

            return results;
        }

        // گرفتن نویسنده با Id داخلی
        public async Task<Author?> GetAuthorByIdAsync(int id)
        {
            return await _context.Authors.FirstOrDefaultAsync(a => a.Id == id);
        }

        // گرفتن نویسنده با OpenLibraryId
        public async Task<Author?> GetAuthorByOpenLibraryIdAsync(string openLibraryId)
        {
            if (string.IsNullOrEmpty(openLibraryId)) return null;
            return await _context.Authors.FirstOrDefaultAsync(a => a.OpenLibraryId == openLibraryId);
        }

        // --- اضافه: Upsert برای Author
        public async Task<Author> UpsertAuthorAsync(Author apiAuthor)
        {
            if (apiAuthor == null) throw new ArgumentNullException(nameof(apiAuthor));
            var key = apiAuthor.OpenLibraryId?.Replace("/authors/", "") ?? "";

            if (string.IsNullOrEmpty(key))
            {
                // اگر apiAuthor.OpenLibraryId خالیه، تلاش کن با نام پیدا کنی
                var byName = await _context.Authors.FirstOrDefaultAsync(a => a.Name.ToLower() == (apiAuthor.Name ?? "").ToLower());
                if (byName != null)
                {
                    // update fields if present
                    byName.Bio = string.IsNullOrWhiteSpace(byName.Bio) ? apiAuthor.Bio : byName.Bio;
                    byName.BirthDate = byName.BirthDate ?? apiAuthor.BirthDate;
                    byName.DeathDate = byName.DeathDate ?? apiAuthor.DeathDate;
                    byName.TopWork = byName.TopWork ?? apiAuthor.TopWork;
                    byName.WorkCount = byName.WorkCount ?? apiAuthor.WorkCount;
                    byName.TopSubjects = byName.TopSubjects ?? apiAuthor.TopSubjects;
                    await _context.SaveChangesAsync();
                    return byName;
                }
            }

            var existing = await _context.Authors.FirstOrDefaultAsync(a => a.OpenLibraryId == key);
            if (existing != null)
            {
                existing.Name = existing.Name ?? apiAuthor.Name;
                existing.Bio = string.IsNullOrWhiteSpace(existing.Bio) ? apiAuthor.Bio : existing.Bio;
                existing.BirthDate = existing.BirthDate ?? apiAuthor.BirthDate;
                existing.DeathDate = existing.DeathDate ?? apiAuthor.DeathDate;
                existing.TopWork = existing.TopWork ?? apiAuthor.TopWork;
                existing.WorkCount = existing.WorkCount ?? apiAuthor.WorkCount;
                existing.TopSubjects = existing.TopSubjects ?? apiAuthor.TopSubjects;
                await _context.SaveChangesAsync();
                return existing;
            }

            // ایجاد نویسنده جدید
            var newAuthor = new Author
            {
                OpenLibraryId = key,
                Name = apiAuthor.Name,
                Bio = apiAuthor.Bio,
                BirthDate = apiAuthor.BirthDate,
                DeathDate = apiAuthor.DeathDate,
                TopWork = apiAuthor.TopWork,
                WorkCount = apiAuthor.WorkCount,
                TopSubjects = apiAuthor.TopSubjects
            };
            _context.Authors.Add(newAuthor);
            await _context.SaveChangesAsync();
            return newAuthor;
        }

        // گرفتن کتاب‌های یک موضوع (از API و سپس ذخیره)
        public async Task<List<Book>> GetBooksBySubjectAsync(string subject, int limit = 20)
        {
            if (string.IsNullOrWhiteSpace(subject))
                return new List<Book>();

            // بررسی کتاب‌ها در DB
            var booksInDb = await _context.Books
                .Include(b => b.BookSubjects).ThenInclude(bs => bs.Subject)
                .Include(b => b.Author)
                .Include(b => b.Publisher)
                .Where(b => b.BookSubjects.Any(bs => bs.Subject.Title.ToLower() == subject.ToLower()))
                .ToListAsync();

            if (booksInDb.Any())
                return booksInDb;


            // اگر نبودن، از API بگیر و ذخیره کن
            var apiBooks = await _openLibraryService.GetSubjectBooksAsync(subject, limit);
            var results = new List<Book>();

            foreach (var apiBook in apiBooks)
            {
                var dbBook = await GetOrCreateFromSearchResultAsync(apiBook);
                if (dbBook != null)
                {
                    // اضافه کردن Subject
                    var subj = await _context.Subjects.FirstOrDefaultAsync(s => s.Title.ToLower() == subject.ToLower());
                    if (subj == null)
                    {
                        subj = new Subject { Title = subject };
                        _context.Subjects.Add(subj);
                        await _context.SaveChangesAsync();
                    }

                    if (!dbBook.BookSubjects.Any(bs => bs.SubjectId == subj.Id))
                    {
                        dbBook.BookSubjects.Add(new BookSubjects { Book = dbBook, Subject = subj });
                        await _context.SaveChangesAsync();
                    }

                    results.Add(dbBook);
                }
            }

            return results;
        }

        // آخرین 10 کتاب
        public List<Book> GetLatestBooks(int count = 10)
        {
            return _context.Books
                           .OrderByDescending(b => b.Id)
                           .Take(count)
                           .ToList();
        }

        // 10 کتاب رندوم
        public List<Book> GetRandomBooks(int count = 10)
        {
            return _context.Books
                           .OrderBy(b => Guid.NewGuid()) // ترتیب تصادفی
                           .Take(count)
                           .ToList();
        }

        // گرفتن لیست BookId های علاقه‌مندی یک کاربر
        public async Task<List<int>> GetFavoriteBookIdsByUserAsync(int userId)
        {
            return await _context.FavoriteBooks
                .Where(f => f.UserId == userId)
                .Select(f => f.BookId)
                .ToListAsync();
        }

        // گرفتن کل رکوردهای علاقه‌مندی (در صورت نیاز به اطلاعات کامل)
        public async Task<List<FavoriteBook>> GetFavoriteBooksByUserAsync(int userId)
        {
            return await _context.FavoriteBooks
                .Include(f => f.Book) // اگر بخوای اطلاعات کتاب هم بیاد
                .Where(f => f.UserId == userId)
                .ToListAsync();
        }

        // گرفتن کامنت‌های یک کتاب (ترتیب جدیدترین اول) همراه با اطلاعات کاربر
        public async Task<List<Comment>> GetCommentsByBookIdAsync(int bookId)
        {
            return await _context.Comments
                .Include(c => c.User)
                .Where(c => c.BookId == bookId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        // اضافه کردن کامنت جدید
        public async Task<Comment> AddCommentAsync(int bookId, int userId, string text)
        {
            var comment = new Comment
            {
                BookId = bookId,
                UserId = userId,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            // لود کردن کاربر برای اینکه ViewModel درست پر شود
            await _context.Entry(comment).Reference(c => c.User).LoadAsync();

            return comment;
        }

        // گرفتن کاربر بر اساس Id (برای بررسی نقش/اطلاعات)
        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        // حذف کامنت (فقط مالک یا ادمین می‌تواند حذف کند)
        public async Task<bool> DeleteCommentAsync(int commentId, int userId, bool isAdmin = false)
        {
            var comment = await _context.Comments.FindAsync(commentId);
            if (comment == null) return false;

            if (comment.UserId != userId && !isAdmin)
                return false; // اجازه حذف نداریم

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task AddOrUpdateRatingAsync(int bookId, int userId, int rating)
        {
            var existing = await _context.BookRatings
                .FirstOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId);

            if (existing != null)
            {
                existing.Rating = rating;
                _context.BookRatings.Update(existing);
            }
            else
            {
                _context.BookRatings.Add(new BookRating
                {
                    BookId = bookId,
                    UserId = userId,
                    Rating = rating
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task<double> GetAverageRatingAsync(int bookId)
        {
            var ratings = _context.BookRatings.Where(r => r.BookId == bookId);
            return await ratings.AnyAsync() ? await ratings.AverageAsync(r => r.Rating) : 0;
        }

        public async Task<int> GetUserRatingAsync(int bookId, int userId)
        {
            var rating = await _context.BookRatings
                                       .FirstOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId);
            return rating?.Rating ?? 0;
        }

    }
}
