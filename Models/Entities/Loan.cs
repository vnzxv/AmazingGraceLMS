using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AmazingGraceMVC.Areas.Identity.Data;

namespace AmazingGraceMVC.Models.Entities
{
    public class Loan
    {
        [Key]
        public int LoanId { get; set; }

        [Required]
        public int BookId { get; set; }

        [ForeignKey(nameof(BookId))]
        public Book Book { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public AmazingGraceMVCUser User { get; set; }

        public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;

        public DateTime? DueAt { get; set; }

        public DateTime? ReturnedAt { get; set; }

        [Required]
        public string Status { get; set; } = "Borrowed";
        public DateTime RequestDate { get; set; }

    }
}
