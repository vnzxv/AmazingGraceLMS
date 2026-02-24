using AmazingGraceMVC.Areas.Identity.Data;
using System;
using System.ComponentModel.DataAnnotations;

namespace AmazingGraceMVC.Models.Entities
{
    public enum SuggestionStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    public class BookSuggestions
    {
        [Key]
        public int SuggestionId { get; set; }
        public string UserId { get; set; } 
        public AmazingGraceMVCUser User { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public SuggestionStatus Status { get; set; } = SuggestionStatus.Pending;
        public DateTime CreatedAt { get; set; }
    }
}