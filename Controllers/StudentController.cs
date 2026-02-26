using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.Student;
using AmazingGraceMVC.Models.ViewModels;
using AmazingGraceMVC.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Controllers
{
    public class StudentController : Controller
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly UserManager<AmazingGraceMVCUser> _userManager;
        private readonly RecommenderAgent _recommender;

        public StudentController(
            AmazingGraceMVCContext context,
            UserManager<AmazingGraceMVCUser> userManager,
            RecommenderAgent recommender)
        {
            _context = context;
            _userManager = userManager;
            _recommender = recommender;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            ViewData["UserName"] = user.FirstName;
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "Home";

            // Reading History: only real loans for this student
            var recentLoans = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .OrderByDescending(l => l.BorrowedAt)
                .Take(5)
                .Include(l => l.Book)
                .ToListAsync();

            ViewData["RecentLoans"] = recentLoans;

            // Pending book suggestions by this student
            var bookSuggestions = await _context.BookSuggestions
                .Where(bs => bs.UserId == user.Id && bs.Status == SuggestionStatus.Pending)
                .OrderByDescending(bs => bs.CreatedAt)
                .Take(5)
                .Select(bs => new BookSuggestionViewModel
                {
                    Id = bs.SuggestionId,
                    BookTitle = bs.Title,
                    Author = bs.Author,
                    CreatedAt = bs.CreatedAt
                })
                .ToListAsync();

            ViewData["BookSuggestions"] = bookSuggestions;

            // Book recommendations via contextual bandit
            var recommendedBooks = await _recommender.RecommendAsync(user, topN: 4);
            ViewData["RecommendedBooks"] = recommendedBooks;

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

            ViewData["UserName"] = (await _userManager.GetUserAsync(User))?.FirstName ?? "Student";
            ViewData["UserRole"] = "Student";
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
                FineAmount = (l.DueAt.HasValue && l.DueAt.Value < DateTime.Now && l.Status != "Returned")
                    ? CalculateFine(l.DueAt.Value, l.ReturnedAt)
                    : 0m
            }).ToList();

            ViewData["UserName"] = (await _userManager.GetUserAsync(User))?.FirstName ?? "Student";
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "MyTransactions";
            return View(transactions);
        }

        private decimal CalculateFine(DateTime dueDate, DateTime? returnDate)
        {
            var daysLate = ((returnDate ?? DateTime.Now) - dueDate).Days;
            return daysLate > 0 ? daysLate * 10m : 0m;
        }

        [HttpPost]
        public async Task<IActionResult> RequestBook(string book_title, string book_author)
        {
            if (string.IsNullOrWhiteSpace(book_title))
            {
                TempData["StudentError"] = "Book title is required.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(book_author))
            {
                TempData["StudentError"] = "Author name is required.";
                return RedirectToAction("Index");
            }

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
                TempData["StudentError"] = "You already suggested this book and it's still pending.";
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

            TempData["StudentPending"] = "Your book request is now pending approval.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Recommended(string? category)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // ── Fetch all available categories from DB (non-null, distinct, sorted) ──
            var categories = await _context.Books
                .Where(b => b.Category != null && b.AvailableCopies > 0)
                .Select(b => b.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            // ── Get all books in category (no topN cap so grid shows everything) ──
            var recommendedBooks = await _recommender.RecommendAsync(user, topN: 999, category: category);

            // Fallback: if selected category returns nothing, show all
            if (!recommendedBooks.Any() && !string.IsNullOrWhiteSpace(category))
                recommendedBooks = await _recommender.RecommendAsync(user, topN: 999);

            var viewModel = new RecommendationViewModel
            {
                StudentName = $"{user.FirstName} {user.LastName}",
                RecommendedBooks = recommendedBooks,
                SelectedCategory = category,
                Categories = categories
            };

            ViewData["UserName"] = user.FirstName;
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "Recommended";

            // In Recommended() action:
            var allBooks = await _context.Books.OrderBy(b => b.Title).ToListAsync();
            ViewData["AllBooks"] = allBooks;
            return View(viewModel);
        }

        public async Task<IActionResult> Search(string query)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            List<Book> books = new();

            if (!string.IsNullOrWhiteSpace(query))
            {
                books = await _context.Books
                    .Where(b =>
                        b.Title.Contains(query) ||
                        b.Author.Contains(query) ||
                        (b.Category != null && b.Category.Contains(query)))
                    .ToListAsync();
            }

            var categories = await _context.Books
                .Where(b => b.Category != null && b.AvailableCopies > 0)
                .Select(b => b.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var viewModel = new RecommendationViewModel
            {
                StudentName = $"{user.FirstName} {user.LastName}",
                RecommendedBooks = books,
                SelectedCategory = null,
                Categories = categories
            };

            ViewData["UserName"] = user.FirstName;
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "Recommended";
            ViewData["SearchQuery"] = query;

            // In Search() action:
            ViewData["AllBooks"] = await _context.Books.OrderBy(b => b.Title).ToListAsync();
            return View("Recommended", viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            ViewData["UserName"] = (await _userManager.GetUserAsync(User))?.FirstName ?? "Student";
            ViewData["UserRole"] = "Student";
            ViewData["ActivePage"] = "Recommended";
            return View(book);
        }

        // ── Borrow GET — loads the borrow form ───────────────────────────────
        public async Task<IActionResult> Borrow(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            // Check limit before showing the form
            var systemParams = await _context.SystemParameters.FirstOrDefaultAsync();
            int loanLimit = systemParams?.LoanLimit ?? 3;
            int loanDurationDays = systemParams?.MaxLoanDuration ?? 7;

            int activeLoanCount = await _context.Loans
                .CountAsync(l => l.UserId == user.Id && l.Status == "Borrowed");

            if (activeLoanCount >= loanLimit)
            {
                TempData["StudentError"] = $"You have reached the maximum borrow limit of {loanLimit} book(s). Please return a book before borrowing another.";
                return RedirectToAction("MyBooks");
            }

            ViewData["LoanDurationDays"] = loanDurationDays;
            ViewData["ActivePage"] = "Recommended";
            return View(book);
        }

        // ── ProcessBorrow POST — handles form submission ──────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessBorrow(int BookId, string PickupDate, string PickupTime)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var book = await _context.Books.FindAsync(BookId);
            if (book == null) return NotFound();

            bool alreadyBorrowed = await _context.Loans
                .AnyAsync(l => l.BookId == BookId && l.UserId == user.Id && l.Status == "Borrowed");
            if (alreadyBorrowed)
            {
                TempData["StudentError"] = "You have already borrowed this book.";
                return RedirectToAction("MyBooks");
            }

            // Parse pickup date
            if (!DateTime.TryParse(PickupDate, out var pickupDate))
            {
                TempData["StudentError"] = "Invalid pickup date.";
                return RedirectToAction("Borrow", new { id = BookId });
            }

            // Read system parameters ONCE
            var systemParams = await _context.SystemParameters.FirstOrDefaultAsync();
            int loanLimit = systemParams?.LoanLimit ?? 3;
            int loanDurationDays = systemParams?.MaxLoanDuration ?? 7;

            // Check borrow limit
            int activeLoanCount = await _context.Loans
                .CountAsync(l => l.UserId == user.Id && l.Status == "Borrowed");
            if (activeLoanCount >= loanLimit)
            {
                TempData["StudentError"] = $"You have reached the maximum borrow limit of {loanLimit} book(s). Please return a book before borrowing another.";
                return RedirectToAction("MyBooks");
            }

            // Due date = pickup date + loan duration
            var dueDate = pickupDate.AddDays(loanDurationDays);

            // Combine pickup date + time into BorrowedAt
            DateTime borrowedAt = pickupDate.Date;
            if (!string.IsNullOrWhiteSpace(PickupTime) && TimeSpan.TryParse(PickupTime, out var pickupTime))
                borrowedAt = pickupDate.Date + pickupTime;

            var loan = new Loan
            {
                BookId = book.BookId,
                UserId = user.Id,
                BorrowedAt = borrowedAt,
                DueAt = dueDate,
                Status = "Pending",
                RequestDate = DateTime.UtcNow
            };

            _context.Loans.Add(loan);
            await _context.SaveChangesAsync();

            await _recommender.UpdateScoreAsync(user.Id, BookId, liked: true);

            TempData["StudentSuccess"] = $"You successfully requested '{book.Title}'! " +
                                         $"Due date will be {dueDate:MMM dd, yyyy} " +
                                         $"({loanDurationDays} day(s) from your pickup date).";
            return RedirectToAction("MyBooks");
        }
    }
}