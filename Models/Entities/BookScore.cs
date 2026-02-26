namespace AmazingGraceMVC.Models.Entities
{
    public class BookScore
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int BookId { get; set; }
        public float Score { get; set; } = 0f;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public Book? Book { get; set; }
    }
}