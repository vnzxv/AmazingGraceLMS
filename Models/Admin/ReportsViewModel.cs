namespace AmazingGraceMVC.Models.Admin
{
    public class ReportsViewModel
    {
        // Most Requested
        public List<string> RequestedBookLabels { get; set; } = new();
        public List<int> RequestedBookCounts { get; set; } = new();

        // Monthly Trends
        public List<string> Months { get; set; } = new();
        public List<int> MonthlyLoans { get; set; } = new();
        public List<int> MonthlyReturns { get; set; } = new();

        // Genres
        public List<string> GenreLabels { get; set; } = new();
        public List<int> GenrePercentages { get; set; } = new();

        // Daily Activity
        public List<string> DailyLabels { get; set; } = new();
        public List<int> DailyLoans { get; set; } = new();
        public List<int> DailyReturns { get; set; } = new();
    }
}