using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmazingGraceMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddReadingShelf : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReadingShelves",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BookId = table.Column<int>(type: "int", nullable: false),
                    ShelfStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadingShelves", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReadingShelves_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "BookId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReadingShelves_BookId",
                table: "ReadingShelves",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_ReadingShelves_UserId_BookId",
                table: "ReadingShelves",
                columns: new[] { "UserId", "BookId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReadingShelves_UserId_ShelfStatus",
                table: "ReadingShelves",
                columns: new[] { "UserId", "ShelfStatus" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReadingShelves");
        }
    }
}
