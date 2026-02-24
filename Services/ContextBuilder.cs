using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.ViewModels;

namespace AmazingGraceMVC.Services
{
    public static class ContextBuilder
    {
        public static float[] BuildContextVector(
            User user,
            List<int> borrowedBookIds,
            string[] allCategories)
        {
            float[] vector = new float[1 + borrowedBookIds.Count + allCategories.Length];

            vector[0] = user.Email.Contains("teacher") ? 1f : 0f;

            for (int i = 0; i < borrowedBookIds.Count; i++)
            {
                vector[i + 1] = 1f;
            }

            for (int i = 0; i < allCategories.Length; i++)
            {
                vector[1 + borrowedBookIds.Count + i] = 0f;
            }

            return vector;
        }
    }
}