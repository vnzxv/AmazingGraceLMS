using Microsoft.AspNetCore.Mvc;

namespace AmazingGraceMVC.Models
{
    public class UserProfileViewModel : Controller
    {
  
            public string FullName { get; set; }
            public string Email { get; set; }
            public string IDNumber { get; set; }
            public string Mobile { get; set; }
            public string Gender { get; set; }
            public string Birthday { get; set; }
            public string Age { get; set; }
            public string ProfilePictureUrl { get; set; }
            public string Role { get; set; }
    }
}

