using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.ViewModels;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Data
{
    public class AmazingGraceMVCContext : IdentityDbContext<AmazingGraceMVCUser>
    {
        public AmazingGraceMVCContext(DbContextOptions<AmazingGraceMVCContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<BookSuggestions> BookSuggestions { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<Transactions> Transactions { get; set; }
        public DbSet<SystemParameters> SystemParameters { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<BookScore> BookScores { get; set; } // ← ADDED

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<SystemParameters>()
                .Property(x => x.FinePerDay)
                .HasPrecision(18, 2);

            builder.Entity<SystemParameters>()
                .Property(x => x.LostBookFee)
                .HasPrecision(18, 2);

            // BookScore: one score per user per book
            builder.Entity<BookScore>()
                .HasIndex(s => new { s.UserId, s.BookId })
                .IsUnique();
        }
    }
}