using Ketabyab.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ketabyab.Models.DatabaseContext
{
    public class MyDbContext : DbContext
    {
        public MyDbContext(DbContextOptions<MyDbContext> options) : base(options)
        {
        }

        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<FavoriteBook> FavoriteBooks { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Author> Authors { get; set; }
        public DbSet<Publisher> Publishers { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<BookSubjects> BookSubjects { get; set; }
        public DbSet<Edition> Editions { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<BookRating> BookRatings { get; set; }



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // FavoriteBook: کلید ترکیبی
            modelBuilder.Entity<FavoriteBook>()
                .HasKey(fb => new { fb.UserId, fb.BookId });

            modelBuilder.Entity<FavoriteBook>()
                .HasOne(fb => fb.User)
                .WithMany(u => u.FavoriteBook)
                .HasForeignKey(fb => fb.UserId);

            modelBuilder.Entity<FavoriteBook>()
                .HasOne(fb => fb.Book)
                .WithMany(b => b.FavoriteBooks)
                .HasForeignKey(fb => fb.BookId);

            // BookSubjects: کلید ترکیبی
            modelBuilder.Entity<BookSubjects>()
                .HasKey(bs => new { bs.BookId, bs.SubjectId });

            modelBuilder.Entity<BookSubjects>()
                .HasOne(bs => bs.Book)
                .WithMany(b => b.BookSubjects)
                .HasForeignKey(bs => bs.BookId);

            modelBuilder.Entity<BookSubjects>()
                .HasOne(bs => bs.Subject)
                .WithMany(s => s.BookSubjects)
                .HasForeignKey(bs => bs.SubjectId);

            // Book - Author
            modelBuilder.Entity<Book>()
                .HasOne(b => b.Author)
                .WithMany(a => a.Books)
                .HasForeignKey(b => b.AuthorId)
                .OnDelete(DeleteBehavior.SetNull);

            // Book - Publisher
            modelBuilder.Entity<Book>()
                .HasOne(b => b.Publisher)
                .WithMany(p => p.Books)
                .HasForeignKey(b => b.PublisherId)
                .OnDelete(DeleteBehavior.SetNull);

            // Book - Edition
            modelBuilder.Entity<Edition>()
                .HasOne(e => e.Book)
                .WithMany(b => b.Editions)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            // ایندکس‌ها
            modelBuilder.Entity<Book>()
                .HasIndex(b => b.OpenLibraryId);

            modelBuilder.Entity<Author>()
                .HasIndex(a => a.OpenLibraryId);

            modelBuilder.Entity<Edition>()
                .HasKey(e => e.Id);

            // Comment - Book
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.Book)
                .WithMany(b => b.Comments)
                .HasForeignKey(c => c.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            // Comment - User
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
