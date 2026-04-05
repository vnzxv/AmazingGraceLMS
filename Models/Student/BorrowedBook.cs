namespace AmazingGraceMVC.Models.Student
{ 
    public class BorrowedBook
    {
        public int LoanId { get; set; }
        public int BookId { get; set; }
        public string Title { get; set; }
        public string ImagePath { get; set; }
        public DateTime PickupDate { get; set; }
        public TimeSpan PickupTime { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsReturned { get; set; }

        public string Status { get; set; } = "Pending";
        public string ReservationStatus { get; set; } = "PendingPickup";
    }
}
