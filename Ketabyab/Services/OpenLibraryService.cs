using System.Text.Json;
using Ketabyab.Models.Entities;
using Microsoft.AspNetCore.Components.Forms;

namespace Ketabyab.Services
{
    public class OpenLibraryService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenLibraryService> _logger;

        public OpenLibraryService(HttpClient httpClient, ILogger<OpenLibraryService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        private static string GetCoverUrl(int? coverId, string size = "M")
        {
            return coverId.HasValue
                ? $"https://covers.openlibrary.org/b/id/{coverId}-{size}.jpg"
                : "/images/no-cover.png"; // فالبک
        }

        // 📌 1. جستجوی کتاب‌ها
        public async Task<List<Book>> SearchBooksAsync(string query, int limit = 20)
        {
            var url = $"search.json?q={Uri.EscapeDataString(query)}&limit={limit}";
            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var books = new List<Book>();
                if (doc.RootElement.TryGetProperty("docs", out var docs) && docs.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in docs.EnumerateArray())
                    {
                        var workKeyRaw = item.TryGetProperty("key", out var k) ? k.GetString() : null;
                        if (string.IsNullOrEmpty(workKeyRaw)) continue;
                        var workKey = workKeyRaw.Replace("/works/", "").Trim();

                        var book = new Book
                        {
                            OpenLibraryId = workKey,
                            Title = item.TryGetProperty("title", out var t) ? t.GetString() : "Untitled",
                            CoverImage = item.TryGetProperty("cover_i", out var ci) && ci.ValueKind == JsonValueKind.Number
                                ? GetCoverUrl(ci.GetInt32(), "M")
                                : null,
                            PageCount = item.TryGetProperty("number_of_pages_median", out var npm) && npm.ValueKind == JsonValueKind.Number
                                ? npm.GetInt32()
                                : null,
                            PublicationYear = item.TryGetProperty("first_publish_year", out var fpy) && fpy.ValueKind == JsonValueKind.Number
                                ? fpy.GetInt32()
                                : null,
                            Language = item.TryGetProperty("language", out var lang) && lang.ValueKind == JsonValueKind.Array && lang.GetArrayLength() > 0
                                ? lang[0].GetString()
                                : null
                        };

                        // نویسنده: name و author_key (OpenLibraryId)
                        if (item.TryGetProperty("author_name", out var authors) && authors.ValueKind == JsonValueKind.Array)
                        {
                            var authorName = authors[0].GetString();
                            string? authorKey = null;
                            if (item.TryGetProperty("author_key", out var authorKeys) && authorKeys.ValueKind == JsonValueKind.Array)
                            {
                                authorKey = authorKeys[0].GetString();
                            }

                            book.Author = new Author
                            {
                                Name = authorName,
                                OpenLibraryId = authorKey
                            };
                        }

                        // ناشر (اسم)
                        if (item.TryGetProperty("publisher", out var pubs) && pubs.ValueKind == JsonValueKind.Array && pubs.GetArrayLength() > 0)
                        {
                            book.Publisher = new Publisher
                            {
                                Name = pubs[0].GetString()
                                // OpenLibraryId برای ناشر معمولاً در search.json وجود ندارد
                            };
                        }

                        // ادیشن‌ها (کلیدها)
                        if (item.TryGetProperty("edition_key", out var edKeys) && edKeys.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var ek in edKeys.EnumerateArray())
                            {
                                var ekStr = ek.GetString();
                                if (!string.IsNullOrWhiteSpace(ekStr))
                                {
                                    book.Editions.Add(new Edition { EditionKey = ekStr });
                                }
                            }
                        }

                        books.Add(book);
                    }
                }

                return books;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching search results from OpenLibrary.");
                return new List<Book>();
            }
        }

        // 📌 2. جزئیات یک Work
        public async Task<(string? description, List<string> subjects, string? coverUrl)>
            GetWorkDetailsAsync(string workKey)
        {
            workKey = workKey.Replace("/works/", "");
            var url = $"works/{workKey}.json";

            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                string? desc = null;
                if (doc.RootElement.TryGetProperty("description", out var d))
                {
                    desc = d.ValueKind switch
                    {
                        JsonValueKind.String => d.GetString(),
                        JsonValueKind.Object when d.TryGetProperty("value", out var v) => v.GetString(),
                        _ => null
                    };
                }

                List<string> subjects = new();
                if (doc.RootElement.TryGetProperty("subjects", out var s) && s.ValueKind == JsonValueKind.Array)
                {
                    subjects = s.EnumerateArray().Select(x => x.GetString()).Where(x => x != null).ToList()!;
                }

                string? cover = null;
                if (doc.RootElement.TryGetProperty("covers", out var c) && c.ValueKind == JsonValueKind.Array)
                {
                    cover = GetCoverUrl(c[0].GetInt32(), "L");
                }

                return (desc, subjects, cover);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching work details.");
                return (null, new List<string>(), null);
            }
        }

        // 📌 3. جزئیات یک Edition
        public async Task<Edition?> GetEditionDetailsAsync(string editionKey)
        {
            if (editionKey.StartsWith("/books/")) editionKey = editionKey.Replace("/books/", "");
            var url = $"books/{editionKey}.json";
            try
            {
                var resp = await _httpClient.GetAsync(url);
                resp.EnsureSuccessStatusCode();
                using var stream = await resp.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var ed = new Edition
                {
                    EditionKey = editionKey,
                    ISBN10 = doc.RootElement.TryGetProperty("isbn_10", out var i10) && i10.ValueKind == JsonValueKind.Array ? i10[0].GetString() : null,
                    ISBN13 = doc.RootElement.TryGetProperty("isbn_13", out var i13) && i13.ValueKind == JsonValueKind.Array ? i13[0].GetString() : null,
                    NumberOfPages = doc.RootElement.TryGetProperty("number_of_pages", out var np) && np.ValueKind == JsonValueKind.Number ? np.GetInt32() : (int?)null,
                    PublishDate = doc.RootElement.TryGetProperty("publish_date", out var pd) ? pd.GetString() : null,
                    PublisherName = doc.RootElement.TryGetProperty("publishers", out var pubs) && pubs.ValueKind == JsonValueKind.Array ? pubs[0].GetString() : null
                };

                if (doc.RootElement.TryGetProperty("covers", out var covers) && covers.ValueKind == JsonValueKind.Array && covers.GetArrayLength() > 0)
                {
                    ed.CoverUrl = GetCoverUrl(covers[0].GetInt32(), "M");
                }

                return ed;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching edition details");
                return null;
            }
        }

        // 📌 4. جزئیات یک نویسنده
        public async Task<Author?> GetAuthorDetailsAsync(string authorKey)
        {
            if (string.IsNullOrWhiteSpace(authorKey)) return null;
            authorKey = authorKey.Replace("/authors/", "");

            try
            {
                // 1) اول اطلاعات پایه از authors/{id}.json
                var url = $"authors/{authorKey}.json";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var name = doc.RootElement.TryGetProperty("name", out var n) ? n.GetString() : null;
                string? bio = null;
                if (doc.RootElement.TryGetProperty("bio", out var b))
                {
                    bio = b.ValueKind == JsonValueKind.Object && b.TryGetProperty("value", out var bv) ? bv.GetString() : b.GetString();
                }

                var birth = doc.RootElement.TryGetProperty("birth_date", out var bd) ? bd.GetString() : null;
                var death = doc.RootElement.TryGetProperty("death_date", out var dd) ? dd.GetString() : null;

                var author = new Author
                {
                    OpenLibraryId = authorKey,
                    Name = name ?? "Unknown",
                    Bio = bio,
                    BirthDate = birth,
                    DeathDate = death
                };

                if (doc.RootElement.TryGetProperty("photos", out var photos) && photos.ValueKind == JsonValueKind.Array && photos.GetArrayLength() > 0)
                {
                    var photoId = photos[0].GetInt32();
                    author.PhotoUrl = $"https://covers.openlibrary.org/a/id/{photoId}-M.jpg";
                }

                try
                {
                    var sUrl = $"search/authors.json?q={Uri.EscapeDataString(authorKey)}";
                    var sResp = await _httpClient.GetAsync(sUrl);
                    if (sResp.IsSuccessStatusCode)
                    {
                        using var sStream = await sResp.Content.ReadAsStreamAsync();
                        using var sDoc = await JsonDocument.ParseAsync(sStream);

                        if (sDoc.RootElement.TryGetProperty("docs", out var docs) && docs.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var d in docs.EnumerateArray())
                            {
                                // doc.key ممکنه "OL23919A" یا "/authors/OL23919A"
                                var dKey = d.TryGetProperty("key", out var k) ? k.GetString()?.Replace("/authors/", "") : null;
                                if (string.IsNullOrEmpty(dKey)) continue;

                                if (string.Equals(dKey, authorKey, StringComparison.OrdinalIgnoreCase))
                                {
                                    // alternate_names
                                    if (d.TryGetProperty("alternate_names", out var an) && an.ValueKind == JsonValueKind.Array)
                                    {
                                        var names = an.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrEmpty(x));
                                        author.AlternateNames = string.Join(", ", names);
                                    }

                                    // top_work
                                    if (d.TryGetProperty("top_work", out var tw)) author.TopWork = tw.GetString();

                                    // work_count (ممکن است با نام work_count یا work_count باشد)
                                    if (d.TryGetProperty("work_count", out var wc) && wc.ValueKind == JsonValueKind.Number)
                                        author.WorkCount = wc.GetInt32();

                                    // top_subjects
                                    if (d.TryGetProperty("top_subjects", out var ts) && ts.ValueKind == JsonValueKind.Array)
                                    {
                                        var subjects = ts.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrEmpty(x));
                                        author.TopSubjects = string.Join(", ", subjects);
                                    }

                                    break; // یافتیم
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // swallow — این اطلاعات اضافی اگر نیامد مشکلی نیست
                }

                return author;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching author details for {AuthorKey}", authorKey);
                return null;
            }
        }

        // 📌 5. گرفتن کتاب‌های یک موضوع
        public async Task<List<Book>> GetSubjectBooksAsync(string subject, int limit = 20)
        {
            var url = $"subjects/{Uri.EscapeDataString(subject)}.json?limit={limit}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var works = doc.RootElement.TryGetProperty("works", out var w) && w.ValueKind == JsonValueKind.Array
                    ? w
                    : default;

                var books = new List<Book>();

                if (works.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in works.EnumerateArray())
                    {
                        var workKey = item.TryGetProperty("key", out var k) ? k.GetString() : null;
                        if (string.IsNullOrEmpty(workKey)) continue;

                        var book = new Book
                        {
                            OpenLibraryId = workKey.Replace("/works/", ""),
                            Title = item.TryGetProperty("title", out var t) ? t.GetString() : "Untitled",
                            CoverImage = item.TryGetProperty("cover_id", out var ci) && ci.ValueKind == JsonValueKind.Number
                                ? GetCoverUrl(ci.GetInt32())
                                : null
                        };

                        books.Add(book);
                    }
                }

                return books;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching subject books.");
                return new List<Book>();
            }
        }
        // returns list like "OL12345M", without "/books/" prefix
        public async Task<List<string>> GetWorkEditionKeysAsync(string workKey, int limit = 20)
        {
            if (string.IsNullOrWhiteSpace(workKey)) return new List<string>();
            if (workKey.StartsWith("/works/")) workKey = workKey.Replace("/works/", "");
            var url = $"works/{workKey}/editions.json?limit={limit}";

            try
            {
                var resp = await _httpClient.GetAsync(url);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var keys = new List<string>();
                if (doc.RootElement.TryGetProperty("entries", out var entries) && entries.ValueKind == JsonValueKind.Array)
                {
                    foreach (var e in entries.EnumerateArray())
                    {
                        // بعضی نسخه‌ها key بصورت "/books/OL..." است
                        if (e.TryGetProperty("key", out var k) && k.ValueKind == JsonValueKind.String)
                        {
                            var raw = k.GetString();
                            if (!string.IsNullOrEmpty(raw))
                            {
                                raw = raw.Replace("/books/", "").Trim();
                                keys.Add(raw);
                                continue;
                            }
                        }

                        // اگر key نبود، ممکن است edition_key آرایه داشته باشه
                        if (e.TryGetProperty("edition_key", out var ekArr) && ekArr.ValueKind == JsonValueKind.Array && ekArr.GetArrayLength() > 0)
                        {
                            var ek = ekArr[0].GetString();
                            if (!string.IsNullOrEmpty(ek))
                            {
                                keys.Add(ek.Trim());
                            }
                        }
                    }
                }

                return keys;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching work editions from OpenLibrary");
                return new List<string>();
            }
        }

        public async Task<List<Book>> GetAuthorWorksAsync(string authorKey, int limit = 20)
        {
            if (string.IsNullOrWhiteSpace(authorKey)) return new List<Book>();
            authorKey = authorKey.Replace("/authors/", "");
            var url = $"authors/{authorKey}/works.json?limit={limit}";

            try
            {
                var resp = await _httpClient.GetAsync(url);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);

                var list = new List<Book>();
                if (doc.RootElement.TryGetProperty("entries", out var entries) && entries.ValueKind == JsonValueKind.Array)
                {
                    foreach (var e in entries.EnumerateArray())
                    {
                        var workKey = e.TryGetProperty("key", out var wk) ? wk.GetString() : null; // مثل /works/OLxxxW
                        var title = e.TryGetProperty("title", out var t) ? t.GetString() : null;
                        string? cover = null;
                        if (e.TryGetProperty("covers", out var c) && c.ValueKind == JsonValueKind.Array && c.GetArrayLength() > 0)
                            cover = GetCoverUrl(c[0].GetInt32());

                        if (!string.IsNullOrEmpty(workKey) && !string.IsNullOrEmpty(title))
                        {
                            list.Add(new Book
                            {
                                OpenLibraryId = workKey.Replace("/works/", ""),
                                Title = title,
                                CoverImage = cover
                            });
                        }
                    }
                }

                return list;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching author works for {AuthorKey}", authorKey);
                return new List<Book>();
            }
        }

    }
}
