using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.ViewModels;
using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.Entities;

public class SearchController : Controller
{
    private readonly AmazingGraceMVCContext _context;

    public SearchController(AmazingGraceMVCContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string query)
    {
        var vm = new GlobalSearchViewModel
        {
            Query = query
        };

        if (string.IsNullOrWhiteSpace(query))
            return View(vm);

        vm.Books = await _context.Books
            .Where(b =>
                EF.Functions.Like(b.Title, $"%{query}%") ||
                EF.Functions.Like(b.Author, $"%{query}%"))
            .ToListAsync();

        vm.Users = await _context.Users
            .Where(u =>
                EF.Functions.Like(u.FirstName, $"%{query}%") ||
                EF.Functions.Like(u.LastName, $"%{query}%") ||
                EF.Functions.Like(u.Email, $"%{query}%"))
            .ToListAsync();

        vm.Loans = await _context.Loans
            .Include(l => l.Book)
            .Include(l => l.User)
            .Where(l =>
                EF.Functions.Like(l.Book.Title, $"%{query}%"))
            .ToListAsync();

        return View(vm);
    }
}