using System;

namespace AmazingGraceMVC.Models.ViewModels
{
    public class BookSuggestionViewModel
    {
        public int Id { get; set; }
        public string BookTitle { get; set; } = "";
        public string Author { get; set; } = "";
        public string StudentName { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}