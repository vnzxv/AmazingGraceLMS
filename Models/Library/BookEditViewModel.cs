using Microsoft.AspNetCore.Mvc;

namespace AmazingGraceMVC.Models.Library
{
    public class BookEditViewModel : Controller
    {
        public string BookID { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string PublishingHouse { get; set; }
        public int CopyrightYear { get; set; }
        public string PhysicalFeature { get; set; }
        public string AccessionNo { get; set; }
        public string Genre { get; set; }
        public string DeweyDecimal { get; set; }
        public int NumCopies { get; set; }
        public string Status { get; set; }
        public string BookCoverUrl { get; set; }
    }
}
