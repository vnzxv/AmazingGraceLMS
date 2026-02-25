using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Admin;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace AmazingGraceMVC.Controllers
{
    public class AdminController : Controller
    {
        private readonly AmazingGraceMVCContext _context;
        private readonly UserManager<AmazingGraceMVCUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            AmazingGraceMVCContext context,
            UserManager<AmazingGraceMVCUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<AdminController> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }
        public async Task<IActionResult> Index()
        {
            var totalStudents = await _context.Users.CountAsync(u => u.UserType == "Student");
            var totalLibrarians = await _context.Users.CountAsync(u => u.UserType == "Librarian");
            var totalAdmins = await _context.Users.CountAsync(u => u.UserType == "Admin");
            var totalBooks = _context.Books == null ? 0 : await _context.Books.CountAsync();
            var genreGroup = await _context.Books
                .GroupBy(b => b.Category)
                .Select(g => new { Genre = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            var today = DateTime.Today;
            var startMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-7);
            var monthsList = Enumerable.Range(0, 8).Select(i => startMonth.AddMonths(i)).ToList();
            var monthLabels = monthsList.Select(m => m.ToString("MMM")).ToList();

            var loansGrouped = await _context.Loans
                .Where(l => l.BorrowedAt >= startMonth)
                .GroupBy(l => new { l.BorrowedAt.Year, l.BorrowedAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            var returnsGrouped = await _context.Loans
                .Where(l => l.ReturnedAt != null && l.ReturnedAt >= startMonth)
                .GroupBy(l => new { Year = l.ReturnedAt!.Value.Year, Month = l.ReturnedAt!.Value.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            var monthlyLoans = monthsList.Select(m =>
                loansGrouped.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0
            ).ToList();

            var monthlyReturns = monthsList.Select(m =>
                returnsGrouped.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0
            ).ToList();

            var activeLoans = await _context.Loans.CountAsync(l => l.ReturnedAt == null);
            var overdueLoans = await _context.Loans.CountAsync(l =>
                l.ReturnedAt == null && l.DueAt != null && l.DueAt < today);
            
            var pendingSuggestions = await _context.BookSuggestions
                .Include(s => s.User)
                .Where(s => s.Status == SuggestionStatus.Pending)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            var model = new AdminDashboardViewModel
            {
                TotalStudents = totalStudents,
                TotalLibrarians = totalLibrarians,
                TotalAdmins = totalAdmins,
                TotalBooks = totalBooks,
                Months = monthLabels,
                MonthlyLoans = monthlyLoans,
                MonthlyReturns = monthlyReturns,
                GenreLabels = genreGroup.Select(x => x.Genre ?? "Uncategorized").ToList(),
                GenreCounts = genreGroup.Select(x => x.Count).ToList(),
                ActiveLoans = activeLoans,
                OverdueLoans = overdueLoans,
                PendingSuggestions = pendingSuggestions
            };

            ViewData["UserName"] = "Admin";
            ViewData["UserRole"] = "Admin";
            ViewData["ActivePage"] = "Home";

            return View(model);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveSuggestion(int id)
        {
            var suggestion = await _context.BookSuggestions.FindAsync(id);
            if (suggestion != null && suggestion.Status == SuggestionStatus.Pending)
        {
            suggestion.Status = SuggestionStatus.Approved;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectSuggestion(int id)
        {
            var suggestion = await _context.BookSuggestions.FindAsync(id);
            if (suggestion != null && suggestion.Status == SuggestionStatus.Pending)
            {
            suggestion.Status = SuggestionStatus.Rejected;
            await _context.SaveChangesAsync();
            }
        return RedirectToAction("Index");
        }
        [HttpGet]
        public async Task<IActionResult> BookSuggestions()
        {
            var pendingSuggestions = await _context.BookSuggestions
                .Include(s => s.User)
                .Where(s => s.Status == SuggestionStatus.Pending)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return View(pendingSuggestions);
        }

        public async Task<IActionResult> ManageUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            var accounts = new List<UserAccountModel>();
            var today = DateTime.Today;

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "Unassigned";

                var age = 0;
                if (user.Birthday.HasValue)
                {
                    age = today.Year - user.Birthday.Value.Year;
                    if (user.Birthday.Value.Date > today.AddYears(-age)) age--;
                }

                accounts.Add(new UserAccountModel
                {
                    UserID = user.UserID,
                    FirstName = user.FirstName,
                    MiddleName = user.MiddleName,
                    LastName = user.LastName,
                    Email = user.Email ?? "-",        
                    Role = role,
                    UserType = role == "Student" ? "Student" : "Staff",
                    Status = "Active",
                    GradeLevel = user.GradeLevel ?? "-",  
                    Section = user.Section ?? "-",  
                    Birthday = user.Birthday ?? DateTime.MinValue,
                    Age = age                    
                });
            }

            ViewData["ActivePage"] = "Accounts";
            ViewData["UserRole"] = "Admin";

            return View(new ManageAccountsViewModel { Accounts = accounts });
        }

        // adds userr
        [HttpGet]
        public IActionResult AddUser()
        {
            return View(new AdminCreateUserViewModel { Role = "Student" });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(AdminCreateUserViewModel vm)
        {
            _logger.LogInformation("AddUser POST hit. Email={Email}, Role={Role}", vm?.Email, vm?.Role);

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m));

                TempData["Error"] = "Please fix: " + string.Join(" | ", errors);
                return RedirectToAction(nameof(ManageUsers));
            }

            // Check duplicate UserID
            var existingUserID = await _userManager.Users.AnyAsync(u => u.UserID == vm.UserID);
            if (existingUserID)
            {
                TempData["Error"] = "A user with this ID number already exists.";
                return RedirectToAction(nameof(ManageUsers));
            }

            // Check duplicate Email
            var existingEmail = await _userManager.FindByEmailAsync(vm.Email);
            if (existingEmail != null)
            {
                TempData["Error"] = "A user with this email already exists.";
                return RedirectToAction(nameof(ManageUsers));
            }

            if (!await _roleManager.RoleExistsAsync(vm.Role))
            {
                var roleCreate = await _roleManager.CreateAsync(new IdentityRole(vm.Role));
                if (!roleCreate.Succeeded)
                {
                    TempData["Error"] = "Role create failed: " +
                        string.Join(" | ", roleCreate.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(ManageUsers));
                }
            }

            var user = new AmazingGraceMVCUser
            {
                UserName = vm.Email,
                Email = vm.Email,
                EmailConfirmed = true,
                UserID = vm.UserID,
                FirstName = vm.FirstName,
                MiddleName = vm.MiddleName,
                LastName = vm.LastName,
                Birthday = vm.Birthday,
                GradeLevel = vm.GradeLevel,
                Section = vm.Section,
                UserType = vm.Role,
            };

            var createResult = await _userManager.CreateAsync(user, vm.TempPassword);
            if (!createResult.Succeeded)
            {
                TempData["Error"] = "Create failed: " +
                    string.Join(" | ", createResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            var roleResult = await _userManager.AddToRoleAsync(user, vm.Role);
            if (!roleResult.Succeeded)
            {
                TempData["Error"] = "Role assign failed: " +
                    string.Join(" | ", roleResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            TempData["Success"] = $"{vm.Role} '{vm.FirstName} {vm.LastName}' created successfully.";
            return RedirectToAction(nameof(ManageUsers));
        }

        // Deelete
 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "Invalid user ID.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var user = await _userManager.Users
                .FirstOrDefaultAsync(u => u.UserID == userId);

            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Delete failed: " +
                    string.Join(" | ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            TempData["Success"] = $"User '{user.FirstName} {user.LastName}' deleted successfully.";
            return RedirectToAction(nameof(ManageUsers));
        }

        // Ito un sa reports ng students based on their grade level and section
        public async Task<IActionResult> Reports()
        {
            var model = new ReportsViewModel();

            var mostBorrowed = await _context.Loans
                .GroupBy(l => new { l.BookId, l.Book.Title })
                .Select(g => new { g.Key.Title, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToListAsync();

            model.RequestedBookLabels = mostBorrowed.Select(x => x.Title).ToList();
            model.RequestedBookCounts = mostBorrowed.Select(x => x.Count).ToList();

            var today = DateTime.Today;
            var startMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-7);
            var months = Enumerable.Range(0, 8).Select(i => startMonth.AddMonths(i)).ToList();
            model.Months = months.Select(m => m.ToString("MMM")).ToList();

            var borrowed = await _context.Loans
                .Where(l => l.BorrowedAt >= startMonth)
                .GroupBy(l => new { l.BorrowedAt.Year, l.BorrowedAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            var returned = await _context.Loans
                .Where(l => l.ReturnedAt != null && l.ReturnedAt >= startMonth)
                .GroupBy(l => new { l.ReturnedAt!.Value.Year, l.ReturnedAt!.Value.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            model.MonthlyLoans = months.Select(m =>
                borrowed.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0
            ).ToList();

            model.MonthlyReturns = months.Select(m =>
                returned.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Count ?? 0
            ).ToList();

            var genreGroup = await _context.Books
                .GroupBy(b => b.Category)
                .Select(g => new { Genre = g.Key, Count = g.Count() })
                .ToListAsync();

            model.GenreLabels = genreGroup.Select(x => x.Genre ?? "Other").ToList();
            model.GenrePercentages = genreGroup.Select(x => x.Count).ToList();

            var startDate = today.AddDays(-30);
            var dailyLoans = await _context.Loans
                .Where(l => l.BorrowedAt.Date >= startDate)
                .GroupBy(l => l.BorrowedAt.Date)
                .Select(g => new { Date = g.Key, Count = g.Count() })
                .OrderBy(x => x.Date)
                .ToListAsync();

            var sampled = dailyLoans.Where((x, i) => i % 7 == 0).ToList();
            model.DailyLabels = sampled.Select(x => x.Date.ToString("MMM d")).ToList();
            model.DailyLoans = sampled.Select(x => x.Count).ToList();

            ViewData["ActivePage"] = "Reports";
            ViewData["UserRole"] = "Admin";

            return View(model);
        }

        // SETTINGS 
        public async Task<IActionResult> SystemParameters()
        {
            ViewData["ActivePage"] = "Settings";
            ViewData["UserRole"] = "Admin";

            var entity = await _context.SystemParameters.FirstOrDefaultAsync();

            var model = new SystemParametersViewModel
            {
                MaxLoanDuration = entity?.MaxLoanDuration ?? 7,      
                LoanLimit = entity?.LoanLimit ?? 3,          
                MaxRenewals = entity?.MaxRenewals ?? 2,        
                RenewalDuration = entity?.RenewalDuration ?? 7,    
                FinePerDay = entity?.FinePerDay ?? 10m,       
                GracePeriodDays = entity?.GracePeriodDays ?? 3,    
                LostBookFee = entity?.LostBookFee ?? 200m       
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveParameters(SystemParametersViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ActivePage"] = "Settings";
                ViewData["UserRole"] = "Admin";
                return View("SystemParameters", model);
            }

            var entity = await _context.SystemParameters.FirstOrDefaultAsync();
            if (entity == null)
            {
                entity = new SystemParameters();
                _context.SystemParameters.Add(entity);
            }

            entity.MaxLoanDuration = model.MaxLoanDuration;
            entity.LoanLimit = model.LoanLimit;
            entity.MaxRenewals = model.MaxRenewals;
            entity.RenewalDuration = model.RenewalDuration;
            entity.FinePerDay = model.FinePerDay;
            entity.GracePeriodDays = model.GracePeriodDays;
            entity.LostBookFee = model.LostBookFee;
            entity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "System parameters updated successfully.";
            return RedirectToAction(nameof(SystemParameters));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportUsers(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ImportError"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(ManageUsers));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ImportError"] = "Only .csv files are accepted.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var created = 0;
            var skipped = new List<string>();
            var errors = new List<string>();
            var rowNum = 1; 

            using var reader = new System.IO.StreamReader(csvFile.OpenReadStream());

            var header = await reader.ReadLineAsync();
            if (header == null)
            {
                TempData["ImportError"] = "CSV file is empty.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var expectedCols = new[]
            {
                "userid", "firstname", "middlename", "lastname", "email",
                "password", "role", "gradelevel", "section", "birthday"
            };

            var headerCols = header.Split(',')
                .Select(h => h.Trim().Trim('"').ToLower().Replace(" ", ""))
                .ToArray();

            var missingCols = expectedCols.Where(e => !headerCols.Contains(e)).ToList();
            if (missingCols.Any())
            {
                TempData["ImportError"] = $"CSV is missing columns: {string.Join(", ", missingCols)}. " +
                                    "Download the template for the correct format.";
                return RedirectToAction(nameof(ManageUsers));
            }

            string GetCol(string[] cols, string name)
            {
                var i = Array.IndexOf(headerCols, name);
                return i >= 0 && i < cols.Length ? cols[i].Trim().Trim('"') : "";
            }

            while (!reader.EndOfStream)
            {
                rowNum++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitCsvLine(line);

                var userID = GetCol(cols, "userid");
                var firstName = GetCol(cols, "firstname");
                var middleName = GetCol(cols, "middlename");
                var lastName = GetCol(cols, "lastname");
                var email = GetCol(cols, "email");
                var password = GetCol(cols, "password");
                var role = GetCol(cols, "role");
                var gradeLevel = GetCol(cols, "gradelevel");
                var section = GetCol(cols, "section");
                var birthdayStr = GetCol(cols, "birthday");

                if (string.IsNullOrWhiteSpace(userID))
                {
                    errors.Add($"Row {rowNum}: UserID is required.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(email))
                {
                    errors.Add($"Row {rowNum} (ID: {userID}): Email is required.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
                {
                    errors.Add($"Row {rowNum} (ID: {userID}): First and Last name are required.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                {
                    errors.Add($"Row {rowNum} (ID: {userID}): Password must be at least 6 characters.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(role))
                {
                    errors.Add($"Row {rowNum} (ID: {userID}): Role is required.");
                    continue;
                }
                if (role == "Student")
                {
                    if (string.IsNullOrWhiteSpace(gradeLevel))
                    {
                        errors.Add($"Row {rowNum} (ID: {userID}): Grade Level is required for students.");
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(section))
                    {
                        errors.Add($"Row {rowNum} (ID: {userID}): Section is required for students.");
                        continue;
                    }
                }
                if (string.IsNullOrWhiteSpace(birthdayStr))
                {
                    errors.Add($"Row {rowNum} (ID: {userID}): Birthday is required.");
                    continue;
                }

                var existingByEmail = await _userManager.FindByEmailAsync(email);
                if (existingByEmail != null)
                {
                    skipped.Add($"{email} (email already exists)");
                    continue;
                }
                var existingByUserID = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.UserID == userID);
                if (existingByUserID != null)
                {
                    skipped.Add($"{userID} (UserID already exists)");
                    continue;
                }

                DateTime? birthday = null;
                if (!string.IsNullOrWhiteSpace(birthdayStr))
                {
                    if (DateTime.TryParseExact(
                            birthdayStr,
                            new[] { "yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "dd/MM/yyyy" },
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None,
                            out var parsedDate))
                    {
                        birthday = parsedDate;
                    }
                }

                if (!await _roleManager.RoleExistsAsync(role))
                    await _roleManager.CreateAsync(new IdentityRole(role));

                var user = new AmazingGraceMVCUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    UserID = userID,
                    FirstName = firstName,
                    MiddleName = string.IsNullOrWhiteSpace(middleName) ? null : middleName,
                    LastName = lastName,
                    Birthday = birthday,
                    GradeLevel = string.IsNullOrWhiteSpace(gradeLevel) ? null : gradeLevel,
                    Section = string.IsNullOrWhiteSpace(section) ? null : section,
                    UserType = role,
                };

                var result = await _userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, role);
                    created++;
                }
                else
                {
                    var errs = string.Join(", ", result.Errors.Select(e => e.Description));
                    errors.Add($"Row {rowNum} (ID: {userID}, {email}): {errs}");
                }
            }

            // suuuuuuumarry
            var parts = new List<string> { $"{created} user{(created != 1 ? "s" : "")} created" };
            if (skipped.Any()) parts.Add($"{skipped.Count} skipped (duplicate)");
            if (errors.Any()) parts.Add($"{errors.Count} failed");

            TempData["Success"] = string.Join(" · ", parts) + ".";

            if (errors.Any())
                TempData["ImportErrors"] = string.Join(" | ", errors.Take(10));

            return RedirectToAction(nameof(ManageUsers));
        }

        // csv yeeeee
        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            var current = new System.Text.StringBuilder();
            var inQuotes = false;

            foreach (var ch in line)
            {
                if (ch == '"')
                    inQuotes = !inQuotes;
                else if (ch == ',' && !inQuotes)
                { result.Add(current.ToString()); current.Clear(); }
                else
                    current.Append(ch);
            }
            result.Add(current.ToString());
            return result.ToArray();
        }
    }
}