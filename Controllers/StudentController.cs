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

        // ─── GET: /Student  (Dashboard) ──────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Resolve context from query string (default ForYou)
            var context = Request.Query["context"].FirstOrDefault() ?? "ForYou";

            // Gracie recommends + records transactions
            var (recommendedBooks, gracieMessage) =
                await _recommender.RecommendWithMessageAsync(user, context, topN: 8);

            // Feedback summary line
            var likeCount = await _context.RecommendationTransactions
                .CountAsync(t => t.UserId == user.Id && t.TransactionType == "FEEDBACK_POSITIVE");
            var dislikeCount = await _context.RecommendationTransactions
                .CountAsync(t => t.UserId == user.Id && t.TransactionType == "FEEDBACK_NEGATIVE");

            string? feedbackLine = (likeCount + dislikeCount) > 0
                ? $"{likeCount} 👍  ·  {dislikeCount} 👎  so far — Gracie is learning your taste!"
                : null;

            ViewData["RecommendedBooks"] = recommendedBooks;
            ViewData["GracieMessage"] = gracieMessage;
            ViewData["ActiveContext"] = context;
            ViewData["GracieFeedback"] = feedbackLine;

            // Existing data
            var recentLoans = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Include(l => l.Book)
                .OrderByDescending(l => l.BorrowedAt)
                .Take(10)
                .ToListAsync();

            var bookSuggestions = await _context.BookSuggestions   // adjust to your actual DbSet name
                .Where(s => s.UserId == user.Id)
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .Select(s => new BookSuggestionViewModel
                {
                    BookTitle = s.Title,
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();

            ViewData["RecentLoans"] = recentLoans;
            ViewData["BookSuggestions"] = bookSuggestions;

            return View();
        }

        // ─── GET: /Student/ChatPopular ────────────────────────────────────────────────
        /// <summary>
        /// Returns the top 5 most borrowed books library-wide as JSON for the chatbot.
        /// Excludes books already borrowed by the current student.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChatPopular()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var borrowedByStudent = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Select(l => l.BookId)
                .ToListAsync();

            var popular = await _context.Loans
                .Include(l => l.Book)
                .Where(l => l.Book != null && !borrowedByStudent.Contains(l.BookId))
                .GroupBy(l => new { l.BookId, l.Book!.Title, l.Book.Author, l.Book.BookCoverUrl })
                .Select(g => new
                {
                    bookId = g.Key.BookId,
                    title = g.Key.Title,
                    author = g.Key.Author,
                    coverUrl = g.Key.BookCoverUrl,
                    borrowCount = g.Count()
                })
                .OrderByDescending(x => x.borrowCount)
                .Take(5)
                .ToListAsync();

            return Json(popular);
        }

        // ─── GET: /Student/ChatRecent ─────────────────────────────────────────────────
        /// <summary>
        /// Returns the 5 most recently added books as JSON for the chatbot.
        /// Excludes books already borrowed by the current student.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ChatRecent()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var borrowedByStudent = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Select(l => l.BookId)
                .ToListAsync();

            var recent = await _context.Books
                .Where(b => !borrowedByStudent.Contains(b.BookId))
                .OrderByDescending(b => b.BookId)   // highest ID = most recently added
                .Take(5)
                .Select(b => new
                {
                    bookId = b.BookId,
                    title = b.Title,
                    author = b.Author,
                    coverUrl = b.BookCoverUrl
                })
                .ToListAsync();

            return Json(recent);
        }


        public async Task<IActionResult> MyBooks()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // ── 1. Loan history ──────────────────────────────────────────────────────
            var loans = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Include(l => l.Book)
                .OrderByDescending(l => l.BorrowedAt)
                .ToListAsync();

            var model = loans.Select(l => new BorrowedBook
            {
                LoanId = l.LoanId,
                BookId = l.BookId,
                Title = l.Book?.Title ?? "Unknown",
                ImagePath = l.Book?.BookCoverUrl ?? "",
                PickupDate = l.BorrowedAt,
                DueDate = l.DueAt ?? l.BorrowedAt.AddDays(7),
                IsReturned = l.ReturnedAt != null,
            }).ToList();

            // ── 2. Auto-sync loans → ReadingShelf ────────────────────────────────────
            //  • Active loans  → CurrentlyReading
            //  • Returned loans → AlreadyRead
            //  (only inserts if no row exists yet for that user+book combination)

            var activeLoans = loans.Where(l => l.ReturnedAt == null && l.Book != null).ToList();
            var returnedLoans = loans.Where(l => l.ReturnedAt != null && l.Book != null).ToList();

            var existingShelves = await _context.ReadingShelves
                .Where(s => s.UserId == user.Id)
                .ToListAsync();

            var shelfBookIds = existingShelves.Select(s => s.BookId).ToHashSet();

            // Insert missing active-loan books as CurrentlyReading
            foreach (var loan in activeLoans.Where(l => !shelfBookIds.Contains(l.BookId)))
            {
                _context.ReadingShelves.Add(new ReadingShelf
                {
                    UserId = user.Id,
                    BookId = loan.BookId,
                    ShelfStatus = "CurrentlyReading",
                    AddedAt = loan.BorrowedAt,
                });
                shelfBookIds.Add(loan.BookId); // prevent duplicate within this loop
            }

            // Insert missing returned-loan books as AlreadyRead
            // Also upgrade CurrentlyReading → AlreadyRead for books that have been returned
            var returnedBookIds = returnedLoans.Select(l => l.BookId).ToHashSet();
            foreach (var loan in returnedLoans)
            {
                var shelf = existingShelves.FirstOrDefault(s => s.BookId == loan.BookId);
                if (shelf == null)
                {
                    if (!shelfBookIds.Contains(loan.BookId))
                    {
                        _context.ReadingShelves.Add(new ReadingShelf
                        {
                            UserId = user.Id,
                            BookId = loan.BookId,
                            ShelfStatus = "AlreadyRead",
                            AddedAt = loan.BorrowedAt,
                            FinishedAt = loan.ReturnedAt,
                        });
                        shelfBookIds.Add(loan.BookId);
                    }
                }
                else if (shelf.ShelfStatus == "CurrentlyReading")
                {
                    // Book was returned → promote to AlreadyRead
                    shelf.ShelfStatus = "AlreadyRead";
                    shelf.FinishedAt = loan.ReturnedAt ?? DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();

            // ── 3. Reload shelves after sync ─────────────────────────────────────────
            var shelves = await _context.ReadingShelves
                .Where(s => s.UserId == user.Id)
                .Include(s => s.Book)
                .ToListAsync();

            // HashSets for view badges
            var activeLoanBookIds = activeLoans.Select(l => l.BookId).ToHashSet();
            var returnedLoanBookIds = returnedLoans.Select(l => l.BookId).ToHashSet();

            ViewData["CurrentlyReading"] = shelves
                .Where(s => s.ShelfStatus == "CurrentlyReading")
                .Select(s => s.Book!).Where(b => b != null).ToList();

            ViewData["WantToRead"] = shelves
                .Where(s => s.ShelfStatus == "WantToRead")
                .Select(s => s.Book!).Where(b => b != null).ToList();

            ViewData["AlreadyRead"] = shelves
                .Where(s => s.ShelfStatus == "AlreadyRead")
                .Select(s => s.Book!).Where(b => b != null).ToList();

            ViewData["ActiveLoanBookIds"] = activeLoanBookIds;
            ViewData["ReturnedLoanBookIds"] = returnedLoanBookIds;

            // ── 4. Gracie rating prompt ───────────────────────────────────────────────
            var ratedLoanIds = await _context.BookRatings
                .Where(r => r.UserId == user.Id)
                .Select(r => r.LoanId)
                .ToListAsync();

            Loan? promptLoan = null;
            bool isReturned = false;

            var recentReturn = loans.FirstOrDefault(l =>
                l.ReturnedAt != null
                && l.ReturnedAt > DateTime.UtcNow.AddHours(-24)
                && !ratedLoanIds.Contains(l.LoanId));

            if (recentReturn != null) { promptLoan = recentReturn; isReturned = true; }
            else
            {
                promptLoan = loans.FirstOrDefault(l =>
                    l.ReturnedAt == null
                    && (DateTime.UtcNow - l.BorrowedAt).TotalDays >= 3
                    && !ratedLoanIds.Contains(l.LoanId));
            }

            if (promptLoan != null)
            {
                var prompt = await _recommender.BuildRatingPromptAsync(user.Id, promptLoan, isReturned);
                if (prompt != null)
                {
                    ViewData["RatingLoanId"] = promptLoan.LoanId;
                    ViewData["RatingBookId"] = promptLoan.BookId;
                    ViewData["RatingBookTitle"] = promptLoan.Book?.Title;
                    ViewData["RatingBookCover"] = promptLoan.Book?.BookCoverUrl;
                    ViewData["RatingPrompt"] = prompt;
                    ViewData["RatingContext"] = isReturned ? "Returned" : "Active";
                }
            }

            return View(model);
        }

        // ─── GET: /Student/AddToShelf?bookId=5&status=WantToRead ─────────────────────
        [HttpGet]
        public async Task<IActionResult> AddToShelf(int bookId, string status = "WantToRead")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var existing = await _context.ReadingShelves
                .FirstOrDefaultAsync(s => s.UserId == user.Id && s.BookId == bookId);

            if (existing != null)
            {
                existing.ShelfStatus = status;
                if (status == "AlreadyRead") existing.FinishedAt = DateTime.UtcNow;
            }
            else
            {
                _context.ReadingShelves.Add(new ReadingShelf
                {
                    UserId = user.Id,
                    BookId = bookId,
                    ShelfStatus = status,
                    AddedAt = DateTime.UtcNow,
                    FinishedAt = status == "AlreadyRead" ? DateTime.UtcNow : null
                });
            }

            await _context.SaveChangesAsync();

            // Give RL a small reward for engagement
            if (status == "AlreadyRead")
                await _recommender.UpdateScoreAsync(user.Id, bookId, liked: true);

            TempData["StudentSuccess"] = status switch
            {
                "CurrentlyReading" => "📖 Added to Currently Reading!",
                "WantToRead" => "🔖 Added to your Want to Read list!",
                "AlreadyRead" => "✅ Marked as Already Read! Gracie noted that too 💛",
                _ => "Added to shelf!"
            };

            return Redirect(Request.Headers["Referer"].ToString()
                   ?? Url.Action("MyBooks", "Student")!);
        }

        // ─── GET: /Student/MoveShelf?bookId=5&status=AlreadyRead ─────────────────────
        [HttpGet]
        public async Task<IActionResult> MoveShelf(int bookId, string status)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var shelf = await _context.ReadingShelves
                .FirstOrDefaultAsync(s => s.UserId == user.Id && s.BookId == bookId);

            if (shelf != null)
            {
                shelf.ShelfStatus = status;
                if (status == "AlreadyRead") shelf.FinishedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                if (status == "AlreadyRead")
                    await _recommender.UpdateScoreAsync(user.Id, bookId, liked: true);
            }

            TempData["StudentSuccess"] = status switch
            {
                "CurrentlyReading" => "📖 Moved to Currently Reading!",
                "AlreadyRead" => "✅ Marked as finished — amazing! 🎉",
                "WantToRead" => "🔖 Moved to Want to Read.",
                _ => "Shelf updated!"
            };

            return RedirectToAction("MyBooks", "Student");
        }

        // ─── GET: /Student/RemoveFromShelf?bookId=5 ───────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> RemoveFromShelf(int bookId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var shelf = await _context.ReadingShelves
                .FirstOrDefaultAsync(s => s.UserId == user.Id && s.BookId == bookId);

            if (shelf != null)
            {
                _context.ReadingShelves.Remove(shelf);
                await _context.SaveChangesAsync();
            }

            TempData["StudentSuccess"] = "Removed from shelf.";
            return RedirectToAction("MyBooks", "Student");
        }

        [HttpGet]
        public async Task<IActionResult> RateBook(int bookId, int loanId, int rating, string context = "Active")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            Loan? loan = null;
            if (loanId > 0)
                loan = await _context.Loans
                    .Include(l => l.Book)
                    .FirstOrDefaultAsync(l => l.LoanId == loanId);

            var prompt = loan != null
                ? await _recommender.BuildRatingPromptAsync(user.Id, loan, context == "Returned")
                  ?? "Rated from inline feedback"
                : "Rated from inline feedback";

            await _recommender.RecordRatingAsync(user.Id, bookId, loanId, rating, prompt);

            TempData["FeedbackToast"] = rating switch
            {
                -1 => "Got it — Gracie won't recommend books like that anymore! 👍",
                1 => "Gracie's noting that down! More similar picks coming your way 📚",
                2 => "You love it! ❤️ Gracie is boosting this category in your profile!",
                _ => "Rating saved!"
            };

            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer)) return Redirect(referer);
            return RedirectToAction(loanId > 0 ? "MyBooks" : "Recommended", "Student");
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

        // ─── GET: /Student/Recommended?context=ForYou ────────────────────────────────
        public async Task<IActionResult> Recommended(string? context, string? search)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            context ??= "ForYou";

            // ── Netflix rows — all five run in parallel for speed ───────────────────
            var (lovePicks, gracieMessage) = await _recommender.GetWellLoveThisAsync(user, 12);
            var popularBooks = await _recommender.GetManyReadersLoveAsync(user, 12);
            var recentlyAdded = await _recommender.GetRecentlyAddedAsync(user, 12);
            var todayPicks = await _recommender.GetTopPicksTodayAsync(user, 12);
            var (becausePicks, becauseTitle) = await _recommender.GetBecauseYouReadAsync(user, 12);


            // ── Feedback summary ─────────────────────────────────────────────────────
            var likeCount = await _context.RecommendationTransactions
                .CountAsync(t => t.UserId == user.Id && t.TransactionType == "FEEDBACK_POSITIVE");
            var loveCount = await _context.RecommendationTransactions
                .CountAsync(t => t.UserId == user.Id && t.TransactionType == "FEEDBACK_LOVE");
            var dislikeCount = await _context.RecommendationTransactions
                .CountAsync(t => t.UserId == user.Id && t.TransactionType == "FEEDBACK_NEGATIVE");

            string? feedbackLine = (likeCount + loveCount + dislikeCount) > 0
                ? $"❤️ {loveCount}  ·  👍 {likeCount}  ·  👎 {dislikeCount} — Gracie is learning your taste!"
                : null;

            ViewData["GracieMessage"] = gracieMessage;
            ViewData["ActiveContext"] = context;
            ViewData["GracieFeedback"] = feedbackLine;
            ViewData["SearchQuery"] = search;
            ViewData["AllBooks"] = await _context.Books.ToListAsync();
            ViewData["WellLoveThis"] = lovePicks;
            ViewData["ManyReadersLove"] = popularBooks;
            ViewData["RecentlyAdded"] = recentlyAdded;
            ViewData["TopPicksToday"] = todayPicks;
            ViewData["BecauseYouRead"] = becausePicks;
            ViewData["BecauseYouReadTitle"] = becauseTitle;

            var viewModel = new RecommendationViewModel { RecommendedBooks = lovePicks };
            return View(viewModel);
        }


        // ─── GET: /Student/Details/{id}?context=ForYou ───────────────────────────
        public async Task<IActionResult> Details(int id, string? context)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            context ??= "ForYou";

            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            // Gracie message for this specific book detail page
            var (_, gracieMessage) =
                await _recommender.RecommendWithMessageAsync(user, context, topN: 1);

            // Related books (same category, excluding this one)
            var relatedBooks = await _context.Books
                .Where(b => b.Category == book.Category && b.BookId != id)
                .Take(6)
                .ToListAsync();

            ViewData["GracieMessage"] = gracieMessage;
            ViewData["ActiveContext"] = context;
            ViewData["RelatedBooks"] = relatedBooks;

            return View(book);
        }



        // ─── GET: /Student/BookFeedback?bookId=5&liked=true&context=ForYou ───────
        /// <summary>
        /// Per-book thumbs-up / thumbs-down from the recommendation grid.
        /// Records FEEDBACK transaction + updates RL score.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BookFeedback(int bookId, bool liked, string context = "ForYou")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            await _recommender.RecordFeedbackAsync(user.Id, bookId, liked, context);

            TempData["FeedbackToast"] = liked
            ? "👍 Thanks! Gracie has boosted similar books for you."
            : "👎 Got it! Gracie will avoid books like this.";


            // Return to wherever the user came from
            return Redirect(Request.Headers["Referer"].ToString()
                   ?? Url.Action("Recommended", "Student")!);
        }

        // ─── GET: /Student/GracieFeedback?liked=true&context=ForYou ─────────────
        /// <summary>
        /// General "are you loving the recommendations?" feedback widget.
        /// Does NOT target a specific book — applies a general signal to the most
        /// recently recommended books.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GracieFeedback(bool liked, string context = "ForYou")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Apply feedback to the last 3 books recommended to this user
            var recentRecs = await _context.RecommendationTransactions
                .Where(t => t.UserId == user.Id
                         && t.TransactionType == "RECOMMENDATION"
                         && t.RecommendationContext == context)
                .OrderByDescending(t => t.CreatedAt)
                .Take(3)
                .ToListAsync();

            foreach (var tx in recentRecs)
                await _recommender.RecordFeedbackAsync(user.Id, tx.BookId, liked, context);

            TempData["FeedbackToast"] = liked
            ? "💛 Gracie is so glad you're enjoying the picks! More on the way."
            : "📝 Thanks for the honest feedback — Gracie is already adjusting!";

            return Redirect(Request.Headers["Referer"].ToString()
                   ?? Url.Action("Index", "Student")!);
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