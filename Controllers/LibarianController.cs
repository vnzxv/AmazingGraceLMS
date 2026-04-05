using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.Librarian;
using AmazingGraceMVC.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Controllers
{
    public class LibrarianController : Controller
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly UserManager<AmazingGraceMVCUser> _userManager;

        public LibrarianController(
            AmazingGraceMVCContext context,
            UserManager<AmazingGraceMVCUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ── Helper: sets ViewData every Librarian page needs ──────────────────
        private async Task SetLibrarianViewDataAsync(string activePage)
        {
            var user = await _userManager.GetUserAsync(User);
            ViewData["UserName"] = user?.FirstName ?? "Librarian";
            ViewData["UserRole"] = "Librarian";
            ViewData["ActivePage"] = activePage;
        }

        // ── Dashboard Index ───────────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            await SetLibrarianViewDataAsync("Home");

            var model = new LibrarianDashboardViewModel();

            // Totals
            model.TotalBooks = await _context.Books.CountAsync();
            model.TotalStudents = await _context.Users.CountAsync(u => u.UserType == "Student");
            model.TotalLibrarians = await _context.Users.CountAsync(u => u.UserType == "Librarian");

            // Suggestions
            model.ApprovedOrRejectedSuggestions = await _context.BookSuggestions
                .Include(s => s.User)
                .Where(s => s.Status == SuggestionStatus.Approved || s.Status == SuggestionStatus.Rejected)
                .ToListAsync();

            // ── Due counts by period ──────────────────────────────────────────
            var today = DateTime.Today;
            var weekEnd = today.AddDays(7);
            var monthEnd = today.AddDays(30);
            var yearEnd = today.AddDays(365);

            var activeLoans = await _context.Loans
                .Include(l => l.User)
                .Include(l => l.Book)
                .Where(l => l.Status != "Returned" && l.DueAt.HasValue)
                .ToListAsync();

            // Today: due date is today
            model.DueToday = activeLoans
                .Where(l => l.DueAt!.Value.Date == today)
                .Select(l => new LoanInfo
                {
                    BorrowerName = $"{l.User.FirstName} {l.User.LastName}",
                    BookTitle = l.Book.Title,
                    BorrowDate = l.BorrowedAt,
                    DueDate = l.DueAt!.Value,
                    IsReturned = false
                }).ToList();

            // Week: due within next 7 days (including today)
            model.DueThisWeek = activeLoans
                .Where(l => l.DueAt!.Value.Date >= today && l.DueAt!.Value.Date <= weekEnd)
                .Select(l => new LoanInfo
                {
                    BorrowerName = $"{l.User.FirstName} {l.User.LastName}",
                    BookTitle = l.Book.Title,
                    BorrowDate = l.BorrowedAt,
                    DueDate = l.DueAt!.Value,
                    IsReturned = false
                }).ToList();

            // Month: due within next 30 days
            model.DueThisMonth = activeLoans
                .Where(l => l.DueAt!.Value.Date >= today && l.DueAt!.Value.Date <= monthEnd)
                .Select(l => new LoanInfo
                {
                    BorrowerName = $"{l.User.FirstName} {l.User.LastName}",
                    BookTitle = l.Book.Title,
                    BorrowDate = l.BorrowedAt,
                    DueDate = l.DueAt!.Value,
                    IsReturned = false
                }).ToList();

            // Year: due within next 365 days
            model.DueThisYear = activeLoans
                .Where(l => l.DueAt!.Value.Date >= today && l.DueAt!.Value.Date <= yearEnd)
                .Select(l => new LoanInfo
                {
                    BorrowerName = $"{l.User.FirstName} {l.User.LastName}",
                    BookTitle = l.Book.Title,
                    BorrowDate = l.BorrowedAt,
                    DueDate = l.DueAt!.Value,
                    IsReturned = false
                }).ToList();

            // Keep Loans for any other dashboard usage
            model.Loans = activeLoans
                .Select(l => new LoanInfo
                {
                    BorrowerName = $"{l.User.FirstName} {l.User.LastName}",
                    BookTitle = l.Book.Title,
                    BorrowDate = l.BorrowedAt,
                    DueDate = l.DueAt!.Value,
                    IsReturned = l.Status.Equals("Returned", StringComparison.OrdinalIgnoreCase)
                }).ToList();

            return View("~/Views/Librarian/Index.cshtml", model);
        }

        // ── Transactions ──────────────────────────────────────────────────────
        public async Task<IActionResult> Transactions(string search, string filter)
        {
            await SetLibrarianViewDataAsync("Transactions");
            ViewData["CurrentFilter"] = filter;

            var loansQuery = _context.Loans
                .Include(l => l.User)
                .Include(l => l.Book)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                loansQuery = loansQuery.Where(l =>
                    l.User.FirstName.ToLower().Contains(search) ||
                    l.User.LastName.ToLower().Contains(search) ||
                    l.Book.Title.ToLower().Contains(search));
            }

            var loans = loansQuery
                .Select(l => new TransactionViewModel
                {
                    Id = l.LoanId,
                    BorrowerName = l.User.FirstName + " " + l.User.LastName,
                    BookTitle = l.Book.Title,
                    DateIssued = l.BorrowedAt,
                    DueDate = l.DueAt ?? DateTime.MinValue,
                    Status = l.Status,
                    ReservationStatus = l.ReservationStatus  // ← ADD THIS
                })
                .ToList();

            loans = filter switch
            {
                "Pending" => loans.Where(l => l.IsPending).ToList(),
                "DueToday" => loans.Where(l => l.IsDueToday).ToList(),
                "Overdue" => loans.Where(l => l.IsOverdue).ToList(),
                "Returned" => loans.Where(l => l.IsReturned).ToList(),
                _ => loans
            };

            return View("~/Views/Librarian/Transactions.cshtml", loans);
        }

        // ── ViewInventory ─────────────────────────────────────────────────────
        public async Task<IActionResult> ViewInventory(string search)
        {
            await SetLibrarianViewDataAsync("Inventory");

            var booksQuery = _context.Books.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                booksQuery = booksQuery.Where(b =>
                    b.Title.ToLower().Contains(search) ||
                    b.Author.ToLower().Contains(search) ||
                    (b.AccessionNo != null && b.AccessionNo.ToLower().Contains(search)) ||
                    (b.Isbn != null && b.Isbn.ToLower().Contains(search)));
            }

            var books = await booksQuery
                .Select(b => new BookViewModel
                {
                    BookID = b.BookId,
                    Title = b.Title,
                    Author = b.Author,
                    AccessionNo = b.AccessionNo,
                    Genre = b.Category,
                    TotalCopies = b.TotalCopies,
                    AvailableCopies = b.AvailableCopies,
                    BookCoverUrl = b.BookCoverUrl
                })
                .ToListAsync();

            return View("~/Views/Librarian/ViewInventory.cshtml", books);
        }

        // ── Redirects ─────────────────────────────────────────────────────────
        public IActionResult AddInventory()
            => RedirectToAction("AddInventory", "Inventory");

        public IActionResult Edit(string id)
        {
            if (!int.TryParse(id, out var bookId))
                return BadRequest("Invalid book id.");
            return RedirectToAction("Edit", "Inventory", new { id = bookId });
        }

        // ── Active Loans ──────────────────────────────────────────────────────
        [HttpPost]
        public IActionResult ActiveLoans()
        {
            var loans = _context.Loans
                .Include(l => l.Book)
                .Include(l => l.User)
                .Where(l => l.Status == "active")
                .ToList();
            return View(loans);
        }

        // ── Search ────────────────────────────────────────────────────────────
        [HttpGet]
        public IActionResult Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return RedirectToAction("ViewInventory", "Inventory");

            query = query.Trim().ToLower();

            var bookExists = _context.Books.Any(b =>
                b.Title.ToLower().Contains(query) ||
                b.Author.ToLower().Contains(query) ||
                (b.AccessionNo != null && b.AccessionNo.ToLower().Contains(query)) ||
                (b.Isbn != null && b.Isbn.ToLower().Contains(query)));

            if (bookExists)
                return RedirectToAction("ViewInventory", "Inventory", new { search = query });

            var transactionExists = _context.Loans
                .Include(l => l.User)
                .Include(l => l.Book)
                .Any(l =>
                    l.User.FirstName.ToLower().Contains(query) ||
                    l.User.LastName.ToLower().Contains(query) ||
                    l.Book.Title.ToLower().Contains(query));

            if (transactionExists)
                return RedirectToAction("Transactions", new { search = query });

            TempData["InventoryError"] = "No matching inventory or transaction found.";
            return RedirectToAction("ViewInventory", "Inventory");
        }

        // ── Manage Suggestions ────────────────────────────────────────────────
        public async Task<IActionResult> ManageSuggestions()
        {
            await SetLibrarianViewDataAsync("Home");

            var suggestions = await _context.BookSuggestions
                .Include(s => s.User)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return View(suggestions);
        }

        // ── Mark Returned ─────────────────────────────────────────────────────
        [HttpPost]
        public IActionResult MarkReturned(int loanId)
        {
            var loan = _context.Loans.Find(loanId);
            if (loan != null)
            {
                loan.Status = "Returned";
                loan.ReturnedAt = DateTime.Now;
                _context.SaveChanges();
            }
            return RedirectToAction("Transactions");
        }

        // ── Confirm Pickup ────────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> ConfirmPickup(int loanId)
        {
            var loan = await _context.Loans.FindAsync(loanId);
            if (loan == null) return NotFound();

            loan.ReservationStatus = "Borrowed";
            loan.Status = "Borrowed";
            loan.BorrowedAt = DateTime.Now;

            // ✅ Decrement available copies instead of setting Status
            var book = await _context.Books.FindAsync(loan.BookId);
            if (book != null && book.AvailableCopies > 0)
                book.AvailableCopies -= 1;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Book marked as picked up!";
            return RedirectToAction("Transactions");
        }

        // ── Expire Reservation (No Show) ──────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> ExpireReservation(int loanId)
        {
            var loan = await _context.Loans.FindAsync(loanId);
            if (loan == null) return NotFound();

            loan.ReservationStatus = "Expired";
            loan.Status = "Expired";

            // ✅ Restore available copies instead of setting Status
            var book = await _context.Books.FindAsync(loan.BookId);
            if (book != null)
                book.AvailableCopies += 1;

            await _context.SaveChangesAsync();
            TempData["Info"] = "Reservation expired. Book is now available again.";
            return RedirectToAction("Transactions");
        }
    }
}