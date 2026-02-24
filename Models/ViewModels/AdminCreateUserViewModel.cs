using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.ViewModels
{
    public class AdminCreateUserViewModel
    {
        [Required]
        public string UserID { get; set; }
        [Required, EmailAddress]
        public string Email { get; set; }
        [Required]
        public string FirstName { get; set; }
        public string? MiddleName { get; set; }
        [Required]
        public string LastName { get; set; }
        [Required]
        public string Role { get; set; }
        [Required, DataType(DataType.Password)]
        public string TempPassword { get; set; }
        public DateTime? Birthday { get; set; }
        public string? GradeLevel { get; set; }
        public string? Section { get; set; }
    }
}