using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Services
{
    /// <summary>
    /// Contextual Bandit Recommender Agent.
    /// 
    /// HOW IT WORKS:
    /// - Each student has a score per book stored in the database (persistent)
    /// - When recommending, it builds a context vector (who is this student, what do they like)
    ///   and scores each candidate book using that context
    /// - It adds a small random noise (epsilon-greedy exploration) so it doesn't always
    ///   recommend the same books — this is the "bandit" part
    /// - When a student borrows a book, UpdateScoreAsync() is called with liked=true (+1 reward)
    /// - When a student returns without finishing or gets overdue, call with liked=false (-0.5 penalty)
    /// - Over time, the scores reflect what each student actually likes = contextual bandit learning
    /// </summary>
    public class RecommenderAgent
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly Random _rng = new Random();

        // Epsilon: probability of random exploration vs exploiting known scores
        // 0.2 = 20% chance of random pick, 80% chance of best known book
        private const float Epsilon = 0.2f;

        public RecommenderAgent(AmazingGraceMVCContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Recommend top N books for a student using contextual bandit scoring.
        /// </summary>
        public async Task<List<Book>> RecommendAsync(AmazingGraceMVCUser user, int topN = 8, string? category = null)
        {
            // Get all books
            var allBooksQuery = _context.Books.AsQueryable();
            if (!string.IsNullOrWhiteSpace(category))
                allBooksQuery = allBooksQuery.Where(b => b.Category == category);

            var allBooks = await allBooksQuery.ToListAsync();

            // Get books this student already borrowed
            var borrowedBookIds = await _context.Loans
                .Where(l => l.UserId == user.Id)
                .Select(l => l.BookId)
                .ToListAsync();

            // Candidate books = not yet borrowed
            var candidates = allBooks
                .Where(b => !borrowedBookIds.Contains(b.BookId))
                .ToList();

            if (!candidates.Any())
                return new List<Book>();

            // Get all categories for context building
            var allCategories = allBooks
                .Select(b => b.Category ?? "Uncategorized")
                .Distinct()
                .ToArray();

            // Get persistent scores from database
            var userScores = await _context.BookScores
                .Where(s => s.UserId == user.Id)
                .Include(s => s.Book)
                .ToListAsync();

            // Build context vector for this student
            var contextVector = ContextBuilder.BuildContextVector(
                user, borrowedBookIds, allCategories, userScores);

            // Score each candidate book using context + learned scores + exploration noise
            var scoredBooks = candidates.Select(book =>
            {
                // Get learned score for this book (default 0)
                var learnedScore = userScores
                    .FirstOrDefault(s => s.BookId == book.BookId)?.Score ?? 0f;

                // Build book's feature vector
                var bookVector = ContextBuilder.BuildBookVector(book, allCategories);

                // Compute contextual relevance
                var contextScore = ContextBuilder.ComputeRelevanceScore(contextVector, bookVector);

                // Epsilon-greedy: add exploration noise
                var explorationNoise = (float)(_rng.NextDouble() * Epsilon);

                // Final score = learned preference + contextual fit + exploration
                var finalScore = learnedScore + contextScore + explorationNoise;

                return new { Book = book, Score = finalScore };
            })
            .OrderByDescending(x => x.Score)
            .Take(topN)
            .Select(x => x.Book)
            .ToList();

            return scoredBooks;
        }

        /// <summary>
        /// Call this when a student borrows or interacts with a book.
        /// liked = true  → +1.0 reward (borrowed)
        /// liked = false → -0.5 penalty (returned early / overdue)
        /// </summary>
        public async Task UpdateScoreAsync(string userId, int bookId, bool liked = true)
        {
            var existing = await _context.BookScores
                .FirstOrDefaultAsync(s => s.UserId == userId && s.BookId == bookId);

            if (existing != null)
            {
                existing.Score += liked ? 1f : -0.5f;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.BookScores.Add(new BookScore
                {
                    UserId = userId,
                    BookId = bookId,
                    Score = liked ? 1f : -0.5f,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}