using Microsoft.AspNetCore.Mvc;

namespace AmazingGraceMVC.Models.Librarian
{
    public class TransactionViewModel
    {
        public int Id { get; set; }
        public string BorrowerName { get; set; } = "";
        public string BookTitle { get; set; } = "";
        public DateTime DateIssued { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = "";
        public string ReservationStatus { get; set; } = "PendingPickup"; // ← ADD THIS

        // your existing computed properties stay the same
        public bool IsReturned => Status.Equals("Returned", StringComparison.OrdinalIgnoreCase);
        public bool IsOverdue => !IsReturned && DueDate < DateTime.Today;
        public bool IsDueToday => !IsReturned && DueDate.Date == DateTime.Today;
        public bool IsPending => !IsReturned && !IsOverdue && !IsDueToday;
        public int DaysOverdue => IsOverdue ? (DateTime.Today - DueDate).Days : 0;
        public int DaysLeft => IsPending ? (DueDate - DateTime.Today).Days : 0;
        public decimal Fine => IsOverdue ? DaysOverdue * 1.00m : 0;
    }
}

