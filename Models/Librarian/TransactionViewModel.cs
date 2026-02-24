using Microsoft.AspNetCore.Mvc;

namespace AmazingGraceMVC.Models.Librarian
{
    public class TransactionViewModel
    {
        public int Id { get; set; }
        public string BorrowerName { get; set; }
        public string BookTitle { get; set; }
        public DateTime DateIssued { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
        public bool IsReturned => Status == "Returned";
        public bool IsOverdue => !IsReturned && DateTime.Today > DueDate;
        public bool IsDueToday => !IsReturned && DateTime.Today == DueDate;
        public bool IsPending => !IsReturned && DateTime.Today < DueDate;
        public int DaysOverdue => IsOverdue ? (DateTime.Today - DueDate).Days : 0;
        public int DaysLeft => IsPending ? (DueDate - DateTime.Today).Days : 0;
        public decimal Fine => DaysOverdue * 10m;
    }
}

