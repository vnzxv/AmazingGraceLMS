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

        [Required]
        public string UserId { get; set; } = string.Empty;

        public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DueAt { get; set; }
        public DateTime? ReturnedAt { get; set; }

        [Required]
        public string Status { get; set; } = "Borrowed";

        public DateTime RequestDate { get; set; }
        public string ReservationStatus { get; set; } = "PendingPickup";
        public DateTime? PickupDeadline { get; set; }

        // ── Navigation properties (ONLY ONCE EACH) ───────────────────
        [ForeignKey(nameof(BookId))]
        public virtual Book Book { get; set; } = null!;

        [ForeignKey(nameof(UserId))]
        public virtual AmazingGraceMVCUser User { get; set; } = null!;
    }
}