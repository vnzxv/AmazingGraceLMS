using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;



namespace AmazingGraceMVC.Models.Librarian
{
    public class BookViewModel
    {
        public int BookID { get; set; }
        public string? Isbn { get; set; }
        public string? BookCode { get; set; }
        [Required(ErrorMessage = "Book title is required")]
        public string Title { get; set; } = string.Empty;
        [Required(ErrorMessage = "Author is required")]
        public string Author { get; set; } = string.Empty;
        public string? PublishingHouse { get; set; }
        public int? CopyrightYear { get; set; }        
        [Required(ErrorMessage = "Physical feature is required")]
        public string PhysicalFeature { get; set; }
        [Required(ErrorMessage = "Accession number is required")]
        [StringLength(50)]
        public string AccessionNo { get; set; }
        [StringLength(100)]
        public string? Genre { get; set; }
        [StringLength(50)]
        public string? DeweyDecimal { get; set; }
        [Range(1, 9999, ErrorMessage = "No. of copies must be at least 1")]
        public int NumCopies { get; set; }
        [Required(ErrorMessage = "Classification is required.")]
        public string Classification { get; set; }
        [StringLength(2000)]
        public string? Summary { get; set; }
        public int AvailableCopies { get; set; }
        public int TotalCopies { get; set; }
        public IFormFile? CoverImageUpload { get; set; }
        public string? CoverImagePath { get; set; }
        public string? BookCoverUrl { get; set; }
    }
}

   