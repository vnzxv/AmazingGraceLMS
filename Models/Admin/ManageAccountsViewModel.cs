namespace AmazingGraceMVC.Models.Admin
{
    public class ManageAccountsViewModel
    {
        public List<UserAccountModel> Accounts { get; set; } = new();
    }

    public class UserAccountModel
    {
        public string UserID { get; set; } 
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Status { get; set; }
        public string UserType { get; set; }
        public string Role { get; set; }
        public string GradeLevel { get; set; }
        public string Section { get; set; }
        public DateTime Birthday { get; set; }
        public int Age { get; set; }
    }
}