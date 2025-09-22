namespace Ketabyab.Models.Entities
{
    public class BookSubjects
    {
        public int BookId { get; set; }
        public Book? Book { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
    }
}
