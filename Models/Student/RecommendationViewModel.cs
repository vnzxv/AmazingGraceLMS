using Microsoft.AspNetCore.Mvc;
using AmazingGraceMVC.Models.Entities;

namespace AmazingGraceMVC.Models.Student
{
    public class RecommendationViewModel
    {
        public string StudentName { get; set; }
        public string SelectedCategory { get; set; }
        public List<Book> RecommendedBooks { get; set; } = new List<Book>();

        // ── Populated from DB — only categories that have available books ──
        public List<string> Categories { get; set; } = new List<string>();
    }
}