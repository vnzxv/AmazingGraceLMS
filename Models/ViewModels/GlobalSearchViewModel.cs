using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Areas.Identity.Data;

public class GlobalSearchViewModel
{
    public string Query { get; set; }
    public List<Book> Books { get; set; } = new();
    public List<AmazingGraceMVCUser> Users { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
}