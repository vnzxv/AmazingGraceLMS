using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.Entities;

namespace AmazingGraceMVC.Services
{
    public static class ContextBuilder
    {
        /// <summary>
        /// Builds a context vector for the contextual bandit.
        /// Features: [isTeacher, borrowCount_normalized, categoryScores...]
        /// </summary>
        public static float[] BuildContextVector(
            AmazingGraceMVCUser user,
            List<int> borrowedBookIds,
            string[] allCategories,
            List<BookScore> userScores)
        {
            int vectorSize = 2 + allCategories.Length;
            float[] vector = new float[vectorSize];

            // Feature 0: is staff/teacher
            vector[0] = (user.UserType != "Student") ? 1f : 0f;

            // Feature 1: normalized borrow count (how active is this student)
            vector[1] = Math.Min(borrowedBookIds.Count / 20f, 1f);

            // Features 2+: average score per category (what genres they prefer)
            for (int i = 0; i < allCategories.Length; i++)
            {
                var categoryScores = userScores
                    .Where(s => s.Book?.Category == allCategories[i])
                    .Select(s => s.Score)
                    .ToList();

                vector[2 + i] = categoryScores.Any()
                    ? categoryScores.Average()
                    : 0f;
            }

            return vector;
        }

        /// <summary>
        /// Computes a dot product score between the context vector and a book's feature vector.
        /// Higher score = more relevant to this student's context.
        /// </summary>
        public static float ComputeRelevanceScore(float[] contextVector, float[] bookVector)
        {
            float score = 0f;
            int len = Math.Min(contextVector.Length, bookVector.Length);
            for (int i = 0; i < len; i++)
                score += contextVector[i] * bookVector[i];
            return score;
        }

        /// <summary>
        /// Builds a feature vector for a book based on its category.
        /// </summary>
        public static float[] BuildBookVector(Book book, string[] allCategories)
        {
            int vectorSize = 2 + allCategories.Length;
            float[] vector = new float[vectorSize];

            vector[0] = 0f; // not teacher-specific
            vector[1] = 0f; // not borrow-count-specific

            for (int i = 0; i < allCategories.Length; i++)
                vector[2 + i] = book.Category == allCategories[i] ? 1f : 0f;

            return vector;
        }
    }
}