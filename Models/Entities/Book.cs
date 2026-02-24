using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.Entities
{
    public class Book
    {
        [Key]
        public int BookId { get; set; }
        public string? Isbn { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Author { get; set; } = string.Empty;
        public string? AccessionNo { get; set; }
        public string? Category { get; set; }
        public string? BookCoverUrl { get; set; }
        public string? Genre { get; set; }
        public string? Status { get; set; } = "Available";

        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ✅ add this
        public ICollection<Loan> Loans { get; set; } = new List<Loan>();
        public string? PhysicalFeature { get; set; }      // Paper, Hardbound, etc.
        public string? Classification { get; set; }       // Textbook, Newspaper, etc.
        public string? Summary { get; set; }              // back-of-book summary
        public string? PublishingHouse { get; set; }
        public int? CopyrightYear { get; set; }
        public string? DeweyDecimal { get; set; }
       
    }
}
