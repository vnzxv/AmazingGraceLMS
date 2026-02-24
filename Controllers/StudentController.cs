using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.Student;
using AmazingGraceMVC.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Controllers
{
    public class StudentController : Controller
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly UserManager<AmazingGraceMVCUser> _userManager;

        public StudentController(AmazingGraceMVCContext context, UserManager<AmazingGraceMVCUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            ViewData["UserName"] = user.FirstName;
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "Home";

            bool hasLoans = await _context.Loans.AnyAsync(l => l.UserId == user.Id);
            // Histoery
            if (!hasLoans)
            {
                var demoBooks = await _context.Books.Take(3).ToListAsync(); 
                foreach (var book in demoBooks)
                {
                    _context.Loans.Add(new Loan
                    {
                        BookId = book.BookId,
                        UserId = user.Id,
                        BorrowedAt = DateTime.Now.AddDays(-30),
                        DueAt = DateTime.Now.AddDays(-20),     
                        ReturnedAt = DateTime.Now.AddDays(-18), 
                        Status = "Returned"
                    });
                }
                await _context.SaveChangesAsync();
            }

            var recentLoans = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .OrderByDescending(l => l.BorrowedAt)
                .Take(5)
                .Include(l => l.Book)
                .ToListAsync();

            ViewData["RecentLoans"] = recentLoans;

            var bookSuggestions = await _context.BookSuggestions
                .Join(
                    _context.Users,
                    bs => bs.UserId,
                    u => u.Id,
                    (bs, u) => new BookSuggestionViewModel
                    {
                        Id = bs.SuggestionId,
                        BookTitle = bs.Title,
                        Author = bs.Author,
                        StudentName = u.FirstName + " " + u.LastName,
                        CreatedAt = bs.CreatedAt
                    }
                )
                .OrderByDescending(bs => bs.CreatedAt)
                .Take(5)
                .ToListAsync();

            ViewData["BookSuggestions"] = bookSuggestions;

            return View("~/Views/Student/Index.cshtml");
        }
        public async Task<IActionResult> MyBooks()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var loans = await _context.Loans
                .Where(l => l.UserId == user.Id && l.Status == "Borrowed")
                .Include(l => l.Book)
                .ToListAsync();

            var borrowedBooks = loans.Select(l => new BorrowedBook
            {
                BookId = l.Book.BookId,
                Title = l.Book.Title,
                ImagePath = l.Book.BookCoverUrl,
                PickupDate = l.BorrowedAt.Date,
                PickupTime = l.BorrowedAt.TimeOfDay,
                DueDate = l.DueAt ?? DateTime.Now
            }).ToList();

            ViewData["ActivePage"] = "MyBooks";
            return View(borrowedBooks); 
        }
        public async Task<IActionResult> MyTransactions()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var loans = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Include(l => l.Book)
                .Include(l => l.User)
                .ToListAsync();

            var transactions = loans.Select(l => new Transactions
            {
                Id = l.LoanId.ToString(),
                UserId = l.UserId,
                BookId = l.BookId,
                BookTitle = l.Book.Title,
                DateIssued = l.BorrowedAt,
                DueDate = l.DueAt ?? DateTime.Now,
                ReturnDate = l.ReturnedAt,
                Status = l.Status,
                BorrowerName = l.User.UserName,
                FineAmount = (l.DueAt.HasValue && l.DueAt.Value < DateTime.Now && l.Status != "Returned") ? CalculateFine(l.DueAt.Value, l.ReturnedAt)
                    : 0m
            }).ToList();

            ViewData["ActivePage"] = "MyTransactions";
            return View(transactions);
        }

        // fine calculations (10 petot)
        private decimal CalculateFine(DateTime dueDate, DateTime? returnDate)
        {
            var daysLate = ((returnDate ?? DateTime.Now) - dueDate).Days;
            return daysLate > 0 ? daysLate * 10m : 0m; 
        }
        [HttpPost]
        public async Task<IActionResult> RequestBook(string book_title, string book_author)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var existingSuggestion = await _context.BookSuggestions
                .FirstOrDefaultAsync(s =>
                    s.UserId == user.Id &&
                    s.Title == book_title &&
                    s.Status == SuggestionStatus.Pending);

            if (existingSuggestion != null)
            {
                TempData["ErrorMessage"] = "You already suggested this book and it's still pending.";
                return RedirectToAction("Index");
            }

            var suggestion = new BookSuggestions
            {
                UserId = user.Id,
                Title = book_title,
                Author = book_author,
                Status = SuggestionStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.BookSuggestions.Add(suggestion);
            await _context.SaveChangesAsync();

            TempData["PendingMessage"] = "Your book request is now pending approval.";
            return RedirectToAction("Index");
        }
        // Recommended Books yes
        public async Task<IActionResult> Recommended()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // Last accepted loan yes
            var lastLoan = await _context.Loans
                .Where(l => l.UserId == user.Id && l.Status == "Accepted")
                .OrderByDescending(l => l.BorrowedAt)
                .Include(l => l.Book)
                .FirstOrDefaultAsync();

            // Already borrowed books yes
            var borrowedBookIds = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Select(l => l.BookId)
                .ToListAsync();

            // Candidate books: not yet borrowed yes
            var candidateBooks = await _context.Books
                .Where(b => !borrowedBookIds.Contains(b.BookId))
                .ToListAsync();

            List<Book> recommendedBooks;

            if (lastLoan != null)
            {
                // Recommend similar category yes
                recommendedBooks = candidateBooks
                    .Where(b => b.Category == lastLoan.Book.Category)
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(8)
                    .ToList();
            }
            else
            {
                // Random recommendations for first-time login
                recommendedBooks = candidateBooks
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(5)
                    .ToList();
            }

            var viewModel = new RecommendationViewModel
            {
                StudentName = $"{user.FirstName} {user.LastName}",
                RecommendedBooks = recommendedBooks
            };

            ViewData["ActivePage"] = "Recommended";
            return View(viewModel);
        }

        // Book Details yes
        public async Task<IActionResult> Details(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            ViewData["ActivePage"] = "Recommended";
            return View(book);
        }

        // Borrow Book Page yes
        public async Task<IActionResult> Borrow(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            ViewData["ActivePage"] = "Recommended";
            return View(book);
        }

        // Process Borrow yes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessBorrow(int BookId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var book = await _context.Books.FindAsync(BookId);
            if (book == null) return NotFound();

            // Prevent duplicate borrow
            bool alreadyBorrowed = await _context.Loans
                .AnyAsync(l => l.BookId == BookId && l.UserId == user.Id && l.Status == "Borrowed");

            if (alreadyBorrowed)
            {
                TempData["ErrorMessage"] = "You have already borrowed this book.";
                return RedirectToAction("MyBooks");
            }

            var loan = new Loan
            {
                BookId = book.BookId,
                UserId = user.Id,
                BorrowedAt = DateTime.UtcNow,
                DueAt = DateTime.UtcNow.AddDays(7),
                Status = "Borrowed",
                RequestDate = DateTime.UtcNow
            };

            _context.Loans.Add(loan);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"You successfully borrowed '{book.Title}'!";
            return RedirectToAction("MyBooks");
        }
    }
}