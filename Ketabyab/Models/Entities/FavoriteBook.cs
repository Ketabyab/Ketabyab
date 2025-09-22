namespace Ketabyab.Models.Entities
{
    public class FavoriteBook
    {
        public int UserId { get; set; }
        public User? User { get; set; }
        public int BookId { get; set; }
        public Book? Book { get; set; }
    }
}
