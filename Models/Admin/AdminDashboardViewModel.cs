using AmazingGraceMVC.Models.Entities;

namespace AmazingGraceMVC.Models.Admin
{
    public class AdminDashboardViewModel
    {
        // Library Overview
        public int TotalStudents { get; set; }
        public int TotalLibrarians { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalBooks { get; set; }

        // User distribution chart
        public int StudentsCount { get; set; }
        public int LibrariansCount { get; set; }

        // Inventory status chart (by Category OR Classification)
        public List<string> InventoryLabels { get; set; } = new();
        public List<int> InventoryValues { get; set; } = new();

        // Optional: loans stats (nice for dashboard)
        public int ActiveLoans { get; set; }
        public int OverdueLoans { get; set; }

        public List<string> Months { get; set; } = new();
        public List<int> MonthlyLoans { get; set; } = new();
        public List<int> MonthlyReturns { get; set; } = new();
        public List<BookSuggestions> PendingSuggestions { get; set; } = new();

        public List<string> GenreLabels { get; set; } = new();
        public List<int> GenreCounts { get; set; } = new();
    }
}
