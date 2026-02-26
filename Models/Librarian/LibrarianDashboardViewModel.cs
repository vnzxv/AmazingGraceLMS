using AmazingGraceMVC.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AmazingGraceMVC.Models.Librarian
{
    public class LibrarianDashboardViewModel
    {
        // Summary Cards
        public int TotalBooks { get; set; }
        public int TotalStudents { get; set; }
        public int TotalLibrarians { get; set; }

        // Loans
        public List<LoanInfo> Loans { get; set; } = new();

        // ── Due by period ─────────────────────────────────────────────────────
        public List<LoanInfo> DueToday { get; set; } = new();
        public List<LoanInfo> DueThisWeek { get; set; } = new();
        public List<LoanInfo> DueThisMonth { get; set; } = new();
        public List<LoanInfo> DueThisYear { get; set; } = new();

        // Suggestions
        public List<BookSuggestions> ApprovedOrRejectedSuggestions { get; set; } = new();

        // Computed Totals
        public int TotalActiveLoans => Loans.Count(l => !l.IsReturned);
        public int TotalOverdue => Loans.Count(l => l.ComputedStatus == "Overdue");
        public decimal TotalFines => Loans.Sum(l => l.Fine);
    }

    public class LoanInfo
    {
        public string BorrowerName { get; set; } = "";
        public string BookTitle { get; set; } = "";
        public DateTime BorrowDate { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsReturned { get; set; }

        // Automatic Status
        public string ComputedStatus
        {
            get
            {
                if (IsReturned) return "Returned";
                if (DateTime.Now.Date > DueDate.Date) return "Overdue";
                if (DateTime.Now.Date == DueDate.Date) return "Due Today";
                return "Pending";
            }
        }

        // Automatic Fine (₱10 per day)
        public decimal Fine
        {
            get
            {
                if (IsReturned || DateTime.Now.Date <= DueDate.Date) return 0;
                int daysLate = (DateTime.Now.Date - DueDate.Date).Days;
                return daysLate * 10;
            }
        }

        // Extra convenience
        public int DaysOverdue => ComputedStatus == "Overdue" ? (DateTime.Now.Date - DueDate.Date).Days : 0;
        public int DaysLeft => ComputedStatus == "Pending" ? (DueDate.Date - DateTime.Now.Date).Days : 0;
    }
}