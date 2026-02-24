using AmazingGraceMVC.Models.Entities;

namespace AmazingGraceMVC.Services
{
    public class RecommenderAgent
    {
        private readonly DatabaseService _db;
        private readonly Random _rng = new Random();

        // Store "bookId => score" per student
        private readonly Dictionary<string, Dictionary<int, float>> _studentBookScores = new();

        public RecommenderAgent(DatabaseService db)
        {
            _db = db;
        }

        // Recommend top N books for a student
        public async Task<List<Book>> RecommendAsync(int studentId, int topN = 5)
        {
            var allBooks = await _db.GetAllBooks();
            var transactions = await _db.GetUserTransactions(studentId);

            var borrowedIds = transactions.Select(t => t.BookId).ToHashSet();

            if (!_studentBookScores.ContainsKey(studentId.ToString()))
                _studentBookScores[studentId.ToString()] = new Dictionary<int, float>();

            var scores = _studentBookScores[studentId.ToString()];

            // Assign default score 0 to unscored books
            foreach (var book in allBooks)
            {
                if (!scores.ContainsKey(book.BookId))
                    scores[book.BookId] = 0f;
            }

            // Filter out already borrowed books
            var candidates = allBooks.Where(b => !borrowedIds.Contains(b.BookId)).ToList();

            // Shuffle candidates a bit for exploration
            return candidates.OrderByDescending(b => scores[b.BookId] + (float)(_rng.NextDouble() * 0.1))
                             .Take(topN)
                             .ToList();
        }

        // Call after a borrow to update the student's scores
        public void UpdateScore(int studentId, int bookId, bool liked = true)
        {
            if (!_studentBookScores.ContainsKey(studentId.ToString()))
                _studentBookScores[studentId.ToString()] = new Dictionary<int, float>();

            var scores = _studentBookScores[studentId.ToString()];

            if (!scores.ContainsKey(bookId))
                scores[bookId] = 0f;

            scores[bookId] += liked ? 1f : -0.5f; 
            // simple reward/punish
        }
    }
}