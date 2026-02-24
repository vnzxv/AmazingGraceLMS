using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.Entities
{
    public class SystemParameters
    {
        [Key]
        public int Id { get; set; }   
        public int MaxLoanDuration { get; set; } = 7;
        public int LoanLimit { get; set; } = 3;
        public int MaxRenewals { get; set; } = 2;
        public int RenewalDuration { get; set; } = 5;
        public decimal FinePerDay { get; set; } = 5.00m;
        public int GracePeriodDays { get; set; } = 1;
        public decimal LostBookFee { get; set; } = 50.00m;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}