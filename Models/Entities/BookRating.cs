namespace AmazingGraceMVC.Models.Entities
{
    /// <summary>
    /// Stores a student's explicit rating on a book they borrowed.
    /// Rating is captured via Gracie's prompt — either while actively borrowing
    /// or right after returning.
    /// </summary>
    public class BookRating
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public int BookId { get; set; }
        public int LoanId { get; set; }

        /// <summary>
        /// -1 = NotForMe  |  1 = ILikeThis  |  2 = ILoveThis
        /// </summary>
        public int RatingValue { get; set; }

        /// <summary>
        /// The Gracie message that was shown when asking for this rating.
        /// Stored so we can audit what prompt triggered what response.
        /// </summary>
        public string GraciePrompt { get; set; } = string.Empty;

        public DateTime RatedAt { get; set; } = DateTime.UtcNow;

        // ── Navigation ────────────────────────────────────────────
        public virtual Book? Book { get; set; }
        public virtual Loan? Loan { get; set; }
    }
}
