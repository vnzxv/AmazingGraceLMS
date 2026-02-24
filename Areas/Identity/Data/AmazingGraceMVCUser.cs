using Microsoft.AspNetCore.Identity;

namespace AmazingGraceMVC.Areas.Identity.Data;

public class AmazingGraceMVCUser : IdentityUser
{
    public string UserID { get; set; }
    public string FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string LastName { get; set; }
    public string UserType { get; set; } = "Student";
    public DateTime? Birthday { get; set; }
    public string? GradeLevel { get; set; }
    public string? Section { get; set; }

}