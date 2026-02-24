using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.ViewModels
{
    public class RegistrationViewModel
    {
        public string UserType { get; set; }

        [Required(ErrorMessage = "ID Number is required")]
        [Display(Name = "ID Number")]
        public string UserID { get; set; }

        [Required(ErrorMessage = "First name is required")]
        public string FirstName { get; set; }

        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Birthday is required")]
        public DateTime? Birthday { get; set; }
        public int Age { get; set; }

        [Required(ErrorMessage = "Email address is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).+$",
        ErrorMessage = "Password must include at least 1 uppercase letter and 1 symbol.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }

        [Display(Name = "Grade Level")]
        public string GradeLevel { get; set; }
        [Display(Name = "Section")]
        public string Section { get; set; }

        //[Display(Name = "Admin Master Key")]
        //public string AdminMasterKey { get; set; }
    }
}