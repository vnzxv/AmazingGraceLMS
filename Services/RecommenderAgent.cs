using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Services
{
    /// <summary>
    /// Gracie — Contextual Bandit Recommender Agent.
    ///
    /// Netflix-style recommendation rows:
    ///   GetWellLoveThisAsync      → personalised RL picks
    ///   GetManyReadersLoveAsync   → most-borrowed library-wide
    ///   GetRecentlyAddedAsync     → newest arrivals
    ///   GetTopPicksTodayAsync     → daily-rotating personalised
    ///   GetBecauseYouReadAsync    → same category as last borrow
    ///
    /// Rating prompts (shown on MyBooks):
    ///   BuildRatingPromptAsync()  → Gracie's "how's it going?" message
    ///   RecordRatingAsync()       → persists rating + fires RL update
    /// </summary>
    public class RecommenderAgent
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly Random _rng = new Random();
        private const float Epsilon = 0.2f;

        private static readonly HashSet<string> IntenseCategories =
            new(StringComparer.OrdinalIgnoreCase)
            { "Horror", "Thriller", "True Crime", "War", "Tragedy" };

        // ── Gracie greeting templates ─────────────────────────────────────────
        private static readonly string[] ForYouGreetings =
        {
            "Hi {name}! Based on everything you've read, I think you'll really love these. Trust me on this one 📚",
            "Hey {name}! I've been going through your reading history and these jumped out at me — I have a good feeling about them ✨",
            "{name}, your taste is honestly great. Here's what I'd put on your shelf next if I were you!",
            "I've been thinking about what to recommend you next, {name}, and I'm genuinely excited about these picks 🎯"
        };
        private static readonly string[] EveningGreetings =
        {
            "Hey {name} 🌙 These are my picks for a cozy read tonight — nothing too heavy, I promise!",
            "Good evening, {name}! I picked these specifically for winding down. Curl up and enjoy 🌟",
            "{name}, if you're looking for something calm and beautiful to read tonight, I've got you covered ✨"
        };
        private static readonly string[] StretchGreetings =
        {
            "{name}, okay hear me out — these are a little outside your usual zone, but I genuinely think you'd enjoy them 🏆",
            "Hey {name}! I want to show you something different. Step outside your comfort zone with me — just this once! 🌍",
            "{name}, I picked these because I think they'd surprise you. Sometimes the best reads are the unexpected ones 🎯"
        };

        // ── Gracie rating prompt templates ────────────────────────────────────
        private static readonly string[] ActiveLoanPrompts =
        {
            "Hey {name}! You've had '{title}' for {days} day{s} now — how's it going so far? Your honest take helps me find your next perfect read 💛",
            "{name}, just checking in! '{title}' has been with you for {days} day{s}. Loving it? Not feeling it? Tell me honestly!",
            "Hi {name}! I'm curious — what do you think of '{title}' so far? {days} day{s} in is usually enough to know 😊"
        };
        private static readonly string[] ReturnedLoanPrompts =
        {
            "Welcome back, {name}! You just returned '{title}' — what did you think? I'll use your rating to find you something even better 📚",
            "Hey {name}! Now that you've returned '{title}', I'd love to know what you thought. Be honest with me!",
            "{name}, you're back! How was '{title}'? Your rating helps me get smarter about what to recommend you next 💛"
        };

        public RecommenderAgent(AmazingGraceMVCContext context)
        {
            _context = context;
        }

        // ════════════════════════════════════════════════════════════════════════
        // NETFLIX-STYLE ROW METHODS
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>"We think you'll love this" — personalised RL picks.</summary>
        public async Task<(List<Book> Books, string GracieMessage)> GetWellLoveThisAsync(
            AmazingGraceMVCUser user, int topN = 10)
            => await RecommendWithMessageAsync(user, "ForYou", topN);

        /// <summary>"Many readers love this" — most borrowed library-wide.</summary>
        public async Task<List<Book>> GetManyReadersLoveAsync(
            AmazingGraceMVCUser user, int topN = 10)
        {
            var borrowedIds = await GetBorrowedIdsAsync(user.Id);
            return await _context.Loans
                .Include(l => l.Book)
                .Where(l => l.Book != null && !borrowedIds.Contains(l.BookId))
                .GroupBy(l => l.BookId)
                .OrderByDescending(g => g.Count())
                .Take(topN)
                .Select(g => g.First().Book!)
                .ToListAsync();
        }

        /// <summary>"Recently added to the library" — newest books by DateAdded.</summary>
        public async Task<List<Book>> GetRecentlyAddedAsync(
            AmazingGraceMVCUser user, int topN = 10)
        {
            var borrowedIds = await GetBorrowedIdsAsync(user.Id);
            return await _context.Books
                .Where(b => !borrowedIds.Contains(b.BookId))
                .OrderByDescending(b => b.BookId)
                .Take(topN)
                .ToListAsync();
        }

        /// <summary>
        /// "Today's top picks for you" — daily-rotating personalised picks.
        /// Seed changes every day so picks refresh at midnight but stay stable intra-day.
        /// </summary>
        public async Task<List<Book>> GetTopPicksTodayAsync(
            AmazingGraceMVCUser user, int topN = 10)
        {
            var borrowedIds = await GetBorrowedIdsAsync(user.Id);
            var userScores = await _context.BookScores.Where(s => s.UserId == user.Id).ToListAsync();
            var allBooks = await _context.Books.Where(b => !borrowedIds.Contains(b.BookId)).ToListAsync();

            var dailySeed = int.Parse(DateTime.Today.ToString("yyyyMMdd"));
            var dailyRng = new Random(dailySeed + user.Id.GetHashCode());

            return allBooks
                .Select(b => new
                {
                    Book = b,
                    Score = (userScores.FirstOrDefault(s => s.BookId == b.BookId)?.Score ?? 0f)
                          + (float)(dailyRng.NextDouble() * 2.0)
                })
                .OrderByDescending(x => x.Score)
                .Take(topN)
                .Select(x => x.Book)
                .ToList();
        }

        /// <summary>
        /// "Because you read [X]" — same category as most recent borrow.
        /// Returns (books, lastBookTitle).
        /// </summary>
        public async Task<(List<Book> Books, string? LastBookTitle)> GetBecauseYouReadAsync(
            AmazingGraceMVCUser user, int topN = 10)
        {
            var lastLoan = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Include(l => l.Book)
                .OrderByDescending(l => l.BorrowedAt)
                .FirstOrDefaultAsync();

            if (lastLoan?.Book == null) return (new List<Book>(), null);

            var borrowedIds = await GetBorrowedIdsAsync(user.Id);
            var books = await _context.Books
                .Where(b => b.Category == lastLoan.Book.Category && !borrowedIds.Contains(b.BookId))
                .OrderBy(_ => Guid.NewGuid())
                .Take(topN)
                .ToListAsync();

            return (books, lastLoan.Book.Title);
        }

        // ════════════════════════════════════════════════════════════════════════
        // RATING PROMPT — shown on MyBooks for active/returned loans
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Builds Gracie's personalised rating prompt for a loan.
        /// Returns null if the loan was already rated.
        /// </summary>
        public async Task<string?> BuildRatingPromptAsync(string userId, Loan loan, bool isReturned)
        {
            var alreadyRated = await _context.BookRatings
                .AnyAsync(r => r.UserId == userId && r.LoanId == loan.LoanId);
            if (alreadyRated) return null;

            var user = await _context.Users.FindAsync(userId) as AmazingGraceMVCUser;
            var firstName = user?.FirstName ?? "there";
            var title = loan.Book?.Title ?? "that book";

            if (isReturned)
            {
                var t = ReturnedLoanPrompts[_rng.Next(ReturnedLoanPrompts.Length)];
                return t.Replace("{name}", firstName).Replace("{title}", title);
            }
            else
            {
                var days = Math.Max(1, (int)(DateTime.UtcNow - loan.BorrowedAt).TotalDays);
                var s = days == 1 ? "" : "s";
                var t = ActiveLoanPrompts[_rng.Next(ActiveLoanPrompts.Length)];
                return t.Replace("{name}", firstName)
                        .Replace("{title}", title)
                        .Replace("{days}", days.ToString())
                        .Replace("{s}", s);
            }
        }

        /// <summary>
        /// Persists rating and fires RL score update.
        /// ratingValue: -1=NotForMe | 1=ILikeThis | 2=ILoveThis
        /// </summary>
        public async Task RecordRatingAsync(
            string userId, int bookId, int loanId, int ratingValue, string graciePrompt)
        {
            var existing = await _context.BookRatings
                .FirstOrDefaultAsync(r => r.UserId == userId && r.LoanId == loanId);
            if (existing != null)
            {
                existing.RatingValue = ratingValue;
                existing.RatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.BookRatings.Add(new BookRating
                {
                    UserId = userId,
                    BookId = bookId,
                    LoanId = loanId,
                    RatingValue = ratingValue,
                    GraciePrompt = graciePrompt,
                    RatedAt = DateTime.UtcNow
                });
            }

            float reward = ratingValue switch
            {
                -1 => -0.5f,
                1 => 0.8f,
                2 => 1.5f,
                _ => 0f
            };
            await UpdateScoreDirectAsync(userId, bookId, reward);

            var txType = ratingValue switch
            {
                -1 => "FEEDBACK_NEGATIVE",
                1 => "FEEDBACK_POSITIVE",
                2 => "FEEDBACK_LOVE",
                _ => "FEEDBACK_NEUTRAL"
            };
            _context.RecommendationTransactions.Add(new RecommendationTransaction
            {
                UserId = userId,
                BookId = bookId,
                RecommendationContext = "RatingPrompt",
                TransactionType = txType,
                GracieMessage = graciePrompt,
                ScoreAtRecommendation = reward,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }

        // ════════════════════════════════════════════════════════════════════════
        // CORE RECOMMEND + FEEDBACK
        // ════════════════════════════════════════════════════════════════════════

        public async Task<(List<Book> Books, string GracieMessage)> RecommendWithMessageAsync(
            AmazingGraceMVCUser user, string context = "ForYou", int topN = 8)
        {
            var books = await RecommendAsync(user, topN, recommendationContext: context);
            var topGenre = await GetTopGenreAsync(user.Id);
            var message = BuildGracieMessage(context, user.FirstName ?? user.UserName ?? "there", topGenre);

            foreach (var book in books)
            {
                var score = await GetCurrentScoreAsync(user.Id, book.BookId);
                await RecordTransactionAsync(user.Id, book.BookId, context, "RECOMMENDATION", message, score);
            }
            return (books, message);
        }

        public async Task<List<Book>> RecommendAsync(
            AmazingGraceMVCUser user,
            int topN = 8,
            string? category = null,
            string recommendationContext = "ForYou")
        {
            var allBooksQuery = _context.Books.AsQueryable();
            if (!string.IsNullOrWhiteSpace(category))
                allBooksQuery = allBooksQuery.Where(b => b.Category == category);

            var allBooks = await allBooksQuery.ToListAsync();
            var borrowedIds = await GetBorrowedIdsAsync(user.Id);
            List<Book> candidates;

            if (recommendationContext == "EveningRead")
            {
                candidates = allBooks
                    .Where(b => !borrowedIds.Contains(b.BookId) && !IntenseCategories.Contains(b.Category ?? ""))
                    .ToList();
            }
            else if (recommendationContext == "StretchPick")
            {
                var borrowedCats = await _context.Loans
                    .Where(l => l.UserId == user.Id).Include(l => l.Book)
                    .Select(l => l.Book!.Category).Distinct().ToListAsync();
                candidates = allBooks
                    .Where(b => !borrowedIds.Contains(b.BookId) && !borrowedCats.Contains(b.Category))
                    .ToList();
                if (!candidates.Any())
                    candidates = allBooks.Where(b => !borrowedIds.Contains(b.BookId)).ToList();
            }
            else
            {
                candidates = allBooks.Where(b => !borrowedIds.Contains(b.BookId)).ToList();
            }

            if (!candidates.Any()) return new List<Book>();

            var allCategories = allBooks.Select(b => b.Category ?? "Uncategorized").Distinct().ToArray();
            var userScores = await _context.BookScores.Where(s => s.UserId == user.Id).Include(s => s.Book).ToListAsync();
            var contextVector = ContextBuilder.BuildContextVector(user, borrowedIds, allCategories, userScores);

            return candidates.Select(book =>
            {
                var learnedScore = userScores.FirstOrDefault(s => s.BookId == book.BookId)?.Score ?? 0f;
                var bookVector = ContextBuilder.BuildBookVector(book, allCategories);
                var contextScore = ContextBuilder.ComputeRelevanceScore(contextVector, bookVector);
                var explorationNoise = (float)(_rng.NextDouble() * Epsilon);
                return new { Book = book, Score = learnedScore + contextScore + explorationNoise };
            })
            .OrderByDescending(x => x.Score).Take(topN).Select(x => x.Book).ToList();
        }

        public async Task RecordFeedbackAsync(string userId, int bookId, bool liked, string context = "ForYou")
        {
            await UpdateScoreAsync(userId, bookId, liked);
            var type = liked ? "FEEDBACK_POSITIVE" : "FEEDBACK_NEGATIVE";
            var message = liked ? "Student liked this — boosting genre score." : "Student disliked this — reducing genre score.";
            var score = await GetCurrentScoreAsync(userId, bookId);
            await RecordTransactionAsync(userId, bookId, context, type, message, score);
        }

        public async Task UpdateScoreAsync(string userId, int bookId, bool liked = true)
            => await UpdateScoreDirectAsync(userId, bookId, liked ? 1f : -0.5f);

        // ── Private helpers ───────────────────────────────────────────────────
        private async Task UpdateScoreDirectAsync(string userId, int bookId, float delta)
        {
            var ex = await _context.BookScores.FirstOrDefaultAsync(s => s.UserId == userId && s.BookId == bookId);
            if (ex != null) { ex.Score += delta; ex.UpdatedAt = DateTime.UtcNow; }
            else _context.BookScores.Add(new BookScore { UserId = userId, BookId = bookId, Score = delta, UpdatedAt = DateTime.UtcNow });
            await _context.SaveChangesAsync();
        }

        private async Task RecordTransactionAsync(string userId, int bookId, string context, string type, string msg, float score)
        {
            _context.RecommendationTransactions.Add(new RecommendationTransaction
            {
                UserId = userId,
                BookId = bookId,
                RecommendationContext = context,
                TransactionType = type,
                GracieMessage = msg,
                ScoreAtRecommendation = score,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }

        private async Task<float> GetCurrentScoreAsync(string userId, int bookId)
        {
            var s = await _context.BookScores.FirstOrDefaultAsync(x => x.UserId == userId && x.BookId == bookId);
            return s?.Score ?? 0f;
        }

        private async Task<string> GetTopGenreAsync(string userId)
        {
            var top = await _context.BookScores.Where(s => s.UserId == userId)
                .Include(s => s.Book).OrderByDescending(s => s.Score).FirstOrDefaultAsync();
            return top?.Book?.Category ?? "Fiction";
        }

        private async Task<List<int>> GetBorrowedIdsAsync(string userId)
            => await _context.Loans.Where(l => l.UserId == userId).Select(l => l.BookId).ToListAsync();

        private string BuildGracieMessage(string context, string firstName, string topGenre)
        {
            string[] templates = context switch
            {
                "EveningRead" => EveningGreetings,
                "StretchPick" => StretchGreetings,
                _ => ForYouGreetings,
            };
            var t = templates[_rng.Next(templates.Length)];
            return t.Replace("{name}", firstName).Replace("{genre}", topGenre);
        }
    }
}
