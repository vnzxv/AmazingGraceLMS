using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.ViewModels;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AmazingGraceMVC.Data
{
    public class AmazingGraceMVCContext : IdentityDbContext<AmazingGraceMVCUser>
    {
        public AmazingGraceMVCContext(DbContextOptions<AmazingGraceMVCContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<RecommendationTransaction> RecommendationTransactions { get; set; }
        public DbSet<BookSuggestions> BookSuggestions { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<Transactions> Transactions { get; set; }
        public DbSet<SystemParameters> SystemParameters { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<BookScore> BookScores { get; set; } // ← ADDED
        public DbSet<BookRating> BookRatings { get; set; }
        public DbSet<ReadingShelf> ReadingShelves { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<SystemParameters>()
                .Property(x => x.FinePerDay)
                .HasPrecision(18, 2);

            builder.Entity<SystemParameters>()
                .Property(x => x.LostBookFee)
                .HasPrecision(18, 2);

            builder.Entity<ReadingShelf>(entity =>
            {
                entity.HasKey(r => r.Id);
                entity.Property(r => r.UserId).IsRequired().HasMaxLength(450);
                entity.Property(r => r.ShelfStatus).IsRequired().HasMaxLength(30);

                entity.HasOne(r => r.Book)
                      .WithMany()
                      .HasForeignKey(r => r.BookId)
                      .OnDelete(DeleteBehavior.Cascade);

                // One shelf entry per student per book
                entity.HasIndex(r => new { r.UserId, r.BookId }).IsUnique();
                entity.HasIndex(r => new { r.UserId, r.ShelfStatus });
            });

            builder.Entity<BookRating>(entity =>
            {
                entity.HasKey(r => r.Id);

                entity.Property(r => r.UserId).IsRequired().HasMaxLength(450);
                entity.Property(r => r.GraciePrompt).HasMaxLength(600);

                entity.HasOne(r => r.Book)
                      .WithMany()
                      .HasForeignKey(r => r.BookId)
                      .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(r => r.Loan)
                      .WithMany()
                      .HasForeignKey(r => r.LoanId)
                      .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(r => new { r.UserId, r.LoanId }).IsUnique();
                entity.HasIndex(r => new { r.UserId, r.BookId });
            });

            // BookScore: one score per user per book
            builder.Entity<BookScore>()
                .HasIndex(s => new { s.UserId, s.BookId })
                .IsUnique();
            // ── RecommendationTransaction ─────────────────────────────────────────
            builder.Entity<RecommendationTransaction>(entity =>
            {
                entity.HasKey(t => t.Id);

                entity.Property(t => t.UserId)
                      .IsRequired()
                      .HasMaxLength(450);

                entity.Property(t => t.RecommendationContext)
                      .IsRequired()
                      .HasMaxLength(50);

                entity.Property(t => t.TransactionType)
                      .IsRequired()
                      .HasMaxLength(30);

                entity.Property(t => t.GracieMessage)
                      .HasMaxLength(500);

                // Navigation: each transaction points to one Book
                entity.HasOne(t => t.Book)
                      .WithMany()
                      .HasForeignKey(t => t.BookId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Index for fast per-user lookups
                entity.HasIndex(t => new { t.UserId, t.CreatedAt });
                entity.HasIndex(t => new { t.UserId, t.TransactionType });
            });
        }
    }
}