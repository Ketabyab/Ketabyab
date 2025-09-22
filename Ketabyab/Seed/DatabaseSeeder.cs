using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ketabyab.Models.DatabaseContext;
using Ketabyab.Models.Entities;
using Ketabyab.Repositories;
using Ketabyab.Services;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Seed
{
    public class DatabaseSeeder
    {
        private readonly MyDbContext _context;
        private readonly OpenLibraryService _service;
        private readonly BookRepository _repository;

        public DatabaseSeeder(MyDbContext context, OpenLibraryService service)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _service = service ?? throw new ArgumentNullException(nameof(service));
            // ساخت ریپازیتوری به صورت دستی (همان کاری که قبلاً می‌کردی)
            _repository = new BookRepository(context, service);
        }
        public async Task SeedAsync()
        {
            // از نسخه async استفاده کنیم (اجتناب از بلاک کردن ترد)
            if (await _context.Books.AnyAsync())
                return; // اگر دیتابیس قبلاً پر شده بود، دوباره اجرا نشود

            var keywords = new[]
            {
                "novel", "science", "history", "philosophy", "poetry",
                "psychology", "art", "technology", "children", "education"
            };

            // برای هر keyword چند نتیجه برداریم: 10 * 10 = 100 کتاب (قابل تنظیم)
            const int limitPerKeyword = 10;

            foreach (var keyword in keywords)
            {
                // فراخوانی API
                List<Book> apiBooks;
                try
                {
                    apiBooks = await _service.SearchBooksAsync(keyword, limitPerKeyword);
                }
                catch
                {
                    // اگر API خطا داد، از آن keyword عبور کن
                    continue;
                }

                if (apiBooks == null || apiBooks.Count == 0)
                    continue;

                foreach (var apiBook in apiBooks)
                {
                    try
                    {
                        // این متد داخل ریپازیتوری هم ذخیره می‌کند و اگر قبلاً وجود داشته باشد آن را بازمی‌گرداند
                        var dbBook = await _repository.GetOrCreateFromSearchResultAsync(apiBook);

                        // enrichment: اگر OpenLibraryId موجود است، جزئیات کامل را بگیر و ذخیره کن
                        if (!string.IsNullOrWhiteSpace(dbBook?.OpenLibraryId))
                        {
                            await _repository.EnrichFromWorkKeyAsync(dbBook.OpenLibraryId);
                        }
                    }
                    catch
                    {
                        // اگر ذخیره یا enrichment برای یک کتاب شکست خورد، بگذار بقیه ادامه پیدا کنند.
                        // در آینده می‌توان لاگ کرد یا جمع‌آوری کرد.
                        continue;
                    }
                }
            }
        }
    }
}
