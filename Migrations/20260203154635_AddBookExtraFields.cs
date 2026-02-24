using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmazingGraceMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddBookExtraFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ISBN",
                table: "Books",
                newName: "Summary");

            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "Books",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhysicalFeature",
                table: "Books",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Classification",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "PhysicalFeature",
                table: "Books");

            migrationBuilder.RenameColumn(
                name: "Summary",
                table: "Books",
                newName: "ISBN");
        }
    }
}
