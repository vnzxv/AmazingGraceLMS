using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.ViewModels
{
    public class Transactions
    {
        public string Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public int BookId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateIssued { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DueDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ReturnDate { get; set; }
        public DateTime RequestDate { get; set; } = DateTime.Now;

        [Required]
        public string Status { get; set; } = "active";

        public decimal FineAmount { get; set; } = 0.00m;

        public DateTime CreatedAt { get; set; }

        public string? BorrowerName { get; set; }

        public string? BookTitle { get; set; }

        public bool IsOverdue =>
            Status != "returned" && DueDate < DateTime.Now;
    }
}
