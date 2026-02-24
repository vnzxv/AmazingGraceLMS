using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.ViewModels;
using MySql.Data.MySqlClient;
using System.Data;
using System.Data.Common;

namespace AmazingGraceMVC.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LibraryConnection");
        }
        private void AddBookParameters(MySqlCommand cmd, Book book)
        {
            cmd.Parameters.AddWithValue("@Title", book.Title);
            cmd.Parameters.AddWithValue("@Author", book.Author);
            cmd.Parameters.AddWithValue("@Isbn", book.Isbn ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@PublishingHouse", book.PublishingHouse ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CopyrightYear", book.CopyrightYear ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@PhysicalFeature", book.PhysicalFeature ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@AccessionNo", book.AccessionNo);
            cmd.Parameters.AddWithValue("@Genre", book.Genre ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@DeweyDecimal", book.DeweyDecimal ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Description", book.Description ?? (object)DBNull.Value); // Description included
            cmd.Parameters.AddWithValue("@Status", book.Status);
        }
        // ==================== USER METHODS ====================
        public async Task<User?> LoginUser(string email, string password)
        {
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new MySqlCommand(
                "SELECT * FROM users WHERE email = @Email AND password = @Password",
                connection);
            cmd.Parameters.AddWithValue("@Email", email);
            cmd.Parameters.AddWithValue("@Password", password);
            using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? MapUser(reader) : null;
        }
        public async Task<List<User>> GetAllUsers()
        {
            var users = new List<User>();

            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new MySqlCommand("SELECT * FROM users ORDER BY created_at DESC", connection);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
                users.Add(MapUser(reader));

            return users;
        }
        // ==================== BOOK METHODS ====================
        public async Task<List<Book>> GetAllBooks()
        {
            var books = new List<Book>();
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new MySqlCommand("SELECT * FROM books ORDER BY title", connection);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                books.Add(MapBook(reader));
            return books;
        }
        public async Task<Book?> GetBookById(int id)
        {
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new MySqlCommand("SELECT * FROM books WHERE id = @Id", connection);
            cmd.Parameters.AddWithValue("@Id", id);
            using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? MapBook(reader) : null;
        }
        // ==================== TRANSACTION METHODS ====================
        public async Task<List<Transactions>> GetUserTransactions(int userId)
        {
            var transactions = new List<Transactions>();
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new MySqlCommand(@"
                SELECT t.*, b.title AS book_title
                FROM transactions t
                JOIN books b ON t.book_id = b.id
                WHERE t.user_id = @UserId
                ORDER BY t.date_issued DESC", connection);
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                transactions.Add(MapTransaction(reader));

            return transactions;
        }
        private User MapUser(DbDataReader reader) => new User
        {
            UserId = reader.GetInt32("userid"),
            Email = reader.GetString("email"),
            FirstName = reader.GetString("first_name"),
            LastName = reader.GetString("last_name"),
            Role = reader.GetString("role"),
            StudentNumber = GetStringOrNull(reader, "student_number"),
            GradeLevel = GetStringOrNull(reader, "grade_level"),
            CreatedAt = reader.GetDateTime("created_at")
        };
        private Book MapBook(DbDataReader reader) => new Book
        {
            BookId = reader.GetInt32("id"),
            Title = reader.GetString("title"),
            Author = reader.GetString("author"),
            Isbn = GetStringOrNull(reader, "isbn"),
            PublishingHouse = GetStringOrNull(reader, "publishing_house"),
            CopyrightYear = GetIntOrNull(reader, "copyright_year"),
            PhysicalFeature = GetStringOrNull(reader, "physical_feature"),
            AccessionNo = reader.GetString("accession_no"),
            Genre = GetStringOrNull(reader, "genre"),
            Description = GetStringOrNull(reader, "description"),
            DeweyDecimal = GetStringOrNull(reader, "dewey_decimal"),
            Status = reader.GetString("status"),
            CreatedAt = reader.GetDateTime("created_at")
        };

        private Transactions MapTransaction(DbDataReader reader) => new Transactions
        {
            UserId = reader.GetString(reader.GetOrdinal("user_id")),
            BookId = reader.GetInt32("book_id"),
            DateIssued = reader.GetDateTime("date_issued"),
            DueDate = reader.GetDateTime("due_date"),
            ReturnDate = GetDateTimeOrNull(reader, "return_date"),
            Status = reader.GetString("status"),
            FineAmount = reader.IsDBNull(reader.GetOrdinal("fine_amount")) ? 0m : reader.GetDecimal("fine_amount"),
            CreatedAt = reader.GetDateTime("created_at"),
            BookTitle = GetStringOrNull(reader, "book_title")
        };

        // ==================== NULLABLE HELPERS ====================

        private string? GetStringOrNull(DbDataReader reader, string columnName)
            => reader.IsDBNull(reader.GetOrdinal(columnName)) ? null : reader.GetString(columnName);

        private int? GetIntOrNull(DbDataReader reader, string columnName)
            => reader.IsDBNull(reader.GetOrdinal(columnName)) ? null : reader.GetInt32(columnName);

        private DateTime? GetDateTimeOrNull(DbDataReader reader, string columnName)
            => reader.IsDBNull(reader.GetOrdinal(columnName)) ? null : reader.GetDateTime(columnName);
    }
}
