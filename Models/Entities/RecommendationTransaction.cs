namespace AmazingGraceMVC.Models.Entities
{
    /// <summary>
    /// Persists every recommendation Gracie delivers + every feedback signal.
    /// Maps to the RecommendationTransactions table in the database.
    /// </summary>
    public class RecommendationTransaction
    {
        public int Id { get; set; }

        // ── Who & what ──────────────────────────────────────────────────────
        public string UserId { get; set; } = string.Empty;
        public int BookId { get; set; }

        // ── Context that triggered the recommendation ────────────────────────
        // "ForYou" | "EveningRead" | "StretchPick"
        public string RecommendationContext { get; set; } = string.Empty;

        // ── Transaction type ─────────────────────────────────────────────────
        // "RECOMMENDATION" | "FEEDBACK_POSITIVE" | "FEEDBACK_NEGATIVE"
        public string TransactionType { get; set; } = "RECOMMENDATION";

        // ── Gracie's natural-language message delivered to the student ───────
        public string GracieMessage { get; set; } = string.Empty;

        // ── Score snapshot at the moment of recommendation ───────────────────
        public float ScoreAtRecommendation { get; set; }

        // ── Timestamps ───────────────────────────────────────────────────────
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ── Navigation properties ────────────────────────────────────────────
        public virtual Book? Book { get; set; }
    }
}
