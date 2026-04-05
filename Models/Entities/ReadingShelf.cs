namespace AmazingGraceMVC.Models.Entities
{
    /// <summary>
    /// A student's personal reading shelf — like Goodreads shelves.
    /// Separate from Loan (which is a library transaction).
    /// One row per student per book.
    /// 
    /// ShelfStatus values:
    ///   "CurrentlyReading" – student is actively reading this
    ///   "WantToRead"       – added to wish list
    ///   "AlreadyRead"      – student marked as finished
    /// </summary>
    public class ReadingShelf
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int BookId { get; set; }

        /// <summary>"CurrentlyReading" | "WantToRead" | "AlreadyRead"</summary>
        public string ShelfStatus { get; set; } = "WantToRead";

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        public DateTime? FinishedAt { get; set; }

        // Navigation
        public virtual Book? Book { get; set; }
    }
}
