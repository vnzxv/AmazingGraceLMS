namespace AmazingGraceMVC.Models.Admin
{
    public class SystemParametersViewModel
    {
        public int MaxLoanDuration { get; set; }
        public int LoanLimit { get; set; }
        public int MaxRenewals { get; set; }
        public int RenewalDuration { get; set; }
        public decimal FinePerDay { get; set; }
        public int GracePeriodDays { get; set; }
        public decimal LostBookFee { get; set; }
    }
}