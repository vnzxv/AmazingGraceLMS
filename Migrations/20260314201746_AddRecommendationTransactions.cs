using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmazingGraceMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddRecommendationTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecommendationTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BookId = table.Column<int>(type: "int", nullable: false),
                    RecommendationContext = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GracieMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ScoreAtRecommendation = table.Column<float>(type: "real", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecommendationTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecommendationTransactions_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "BookId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecommendationTransactions_BookId",
                table: "RecommendationTransactions",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_RecommendationTransactions_UserId_CreatedAt",
                table: "RecommendationTransactions",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RecommendationTransactions_UserId_TransactionType",
                table: "RecommendationTransactions",
                columns: new[] { "UserId", "TransactionType" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecommendationTransactions");
        }
    }
}
