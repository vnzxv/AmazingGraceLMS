using AmazingGraceMVC.Data;
using AmazingGraceMVC.Models.Entities;
using AmazingGraceMVC.Models.Librarian;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Globalization;

namespace AmazingGraceMVC.Controllers.Librarian
{
    public class InventoryController : Controller
    {
        private readonly AmazingGraceMVCContext _context;

        public InventoryController(AmazingGraceMVCContext context)
        {
            _context = context;
        }

        // ── Helper: sets the ViewData every Librarian page needs ──────────────
        private void SetLibrarianViewData(string activePage = "Inventory", string inventoryTab = "View")
        {
            ViewData["UserRole"] = "Librarian";
            ViewData["UserName"] = User.Identity?.Name ?? "Librarian";
            ViewData["ActivePage"] = activePage;
            ViewData["InventoryTab"] = inventoryTab;
        }

        // ── ViewInventory ──────────────────────────────────────────────────────
        public async Task<IActionResult> ViewInventory()
        {
            SetLibrarianViewData("Inventory", "View");

            var books = await _context.Books
                .Select(b => new BookViewModel
                {
                    BookID = b.BookId,
                    Title = b.Title,
                    Author = b.Author,
                    AccessionNo = b.AccessionNo,
                    Genre = b.Category,
                    TotalCopies = b.TotalCopies,
                    AvailableCopies = b.AvailableCopies,
                    BookCoverUrl = b.BookCoverUrl
                })
                .ToListAsync();

            var first = await _context.Books.OrderByDescending(b => b.CreatedAt).FirstOrDefaultAsync();
            System.Diagnostics.Debug.WriteLine($"DB: {_context.Database.GetDbConnection().Database} | FirstAvail: {first?.AvailableCopies}");

            return View("~/Views/Librarian/ViewInventory.cshtml", books);
        }

        // ── AddInventory GET ───────────────────────────────────────────────────
        [HttpGet]
        public IActionResult AddInventory()
        {
            SetLibrarianViewData("Inventory", "Add");
            return View("~/Views/Librarian/addInventory.cshtml", new BookViewModel());
        }

        // ── AddInventory POST ──────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInventory(BookViewModel model)
        {
            ModelState.Remove(nameof(BookViewModel.BookID));

            if (!ModelState.IsValid)
            {
                SetLibrarianViewData("Inventory", "Add");
                return View("~/Views/Librarian/addInventory.cshtml", model);
            }

            if (model.CoverImageUpload != null && model.CoverImageUpload.Length > 0)
            {
                var coverUrl = await SaveCoverAsync(model.CoverImageUpload);
                model.BookCoverUrl = coverUrl;
            }

            var book = new Book
            {
                Title = model.Title,
                Author = model.Author,
                Isbn = model.Isbn,
                AccessionNo = model.AccessionNo,
                Category = model.Genre,
                PublishingHouse = model.PublishingHouse,
                CopyrightYear = model.CopyrightYear,
                DeweyDecimal = model.DeweyDecimal,
                PhysicalFeature = model.PhysicalFeature,
                Classification = model.Classification,
                Summary = model.Summary,
                TotalCopies = model.NumCopies,
                AvailableCopies = model.NumCopies,
                BookCoverUrl = model.BookCoverUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            TempData["InventorySuccess"] = "Book added successfully.";
            return RedirectToAction(nameof(ViewInventory));
        }

        // ── Alias routes ───────────────────────────────────────────────────────
        [HttpGet]
        public Task<IActionResult> Index() => ViewInventory();

        [HttpGet]
        public Task<IActionResult> Inventory() => ViewInventory();

        // ── Edit GET ───────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            SetLibrarianViewData("Inventory", "View");

            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            var model = new BookViewModel
            {
                BookID = book.BookId,
                Title = book.Title,
                Author = book.Author,
                Isbn = book.Isbn,
                AccessionNo = book.AccessionNo,
                Genre = book.Category,
                PublishingHouse = book.PublishingHouse,
                CopyrightYear = book.CopyrightYear,
                DeweyDecimal = book.DeweyDecimal,
                PhysicalFeature = book.PhysicalFeature,
                Classification = book.Classification,
                Summary = book.Summary,
                NumCopies = book.TotalCopies,
                AvailableCopies = book.AvailableCopies,
                BookCoverUrl = book.BookCoverUrl
            };

            return View("~/Views/Librarian/edit.cshtml", model);
        }

        // ── Edit POST ──────────────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BookViewModel model)
        {
            ModelState.Remove(nameof(BookViewModel.BookID));

            if (!ModelState.IsValid)
            {
                SetLibrarianViewData("Inventory", "View");
                return View("~/Views/Librarian/edit.cshtml", model);
            }

            var actualId = id > 0 ? id : model.BookID;

            var book = await _context.Books.FindAsync(actualId);
            if (book == null) return NotFound();

            if (model.CoverImageUpload != null && model.CoverImageUpload.Length > 0)
            {
                var newCoverUrl = await SaveCoverAsync(model.CoverImageUpload);
                if (!string.IsNullOrEmpty(newCoverUrl))
                    book.BookCoverUrl = newCoverUrl;
            }

            var borrowedCount = book.TotalCopies - book.AvailableCopies;
            if (borrowedCount < 0) borrowedCount = 0;

            if (model.NumCopies < borrowedCount)
            {
                ModelState.AddModelError(nameof(BookViewModel.NumCopies),
                    $"Cannot set total copies to {model.NumCopies}. There are already {borrowedCount} copies on loan.");

                SetLibrarianViewData("Inventory", "View");
                return View("~/Views/Librarian/edit.cshtml", model);
            }

            book.Title = model.Title;
            book.Author = model.Author;
            book.Isbn = model.Isbn;
            book.AccessionNo = model.AccessionNo;
            book.Category = model.Genre;
            book.PublishingHouse = model.PublishingHouse;
            book.CopyrightYear = model.CopyrightYear;
            book.DeweyDecimal = model.DeweyDecimal;
            book.PhysicalFeature = model.PhysicalFeature;
            book.Classification = model.Classification;
            book.Summary = model.Summary;
            book.TotalCopies = model.NumCopies;
            book.AvailableCopies = model.NumCopies - borrowedCount;

            await _context.SaveChangesAsync();

            TempData["InventorySuccess"] = "Updated successfully!";
            return RedirectToAction("Edit", new { id = model.BookID });
        }

        // ── Delete GET ─────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            SetLibrarianViewData("Inventory", "View");

            var book = await _context.Books.FindAsync(id);
            if (book == null) return NotFound();

            var model = new BookViewModel
            {
                BookID = book.BookId,
                Title = book.Title,
                Author = book.Author,
                AccessionNo = book.AccessionNo,
                Genre = book.Category,
                NumCopies = book.TotalCopies,
                BookCoverUrl = book.BookCoverUrl
            };

            return View("~/Views/Librarian/delete.cshtml", model);
        }

        // ── Delete POST ────────────────────────────────────────────────────────
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Books
                .Include(b => b.Loans)
                .FirstOrDefaultAsync(b => b.BookId == id);

            if (book == null) return NotFound();

            var hasActiveLoan = book.Loans.Any(l => l.ReturnedAt == null);
            if (hasActiveLoan)
            {
                TempData["Error"] = "Cannot delete: book has active borrow transactions.";
                return RedirectToAction(nameof(ViewInventory));
            }

            _context.Books.Remove(book);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(ViewInventory));
        }

        // ── ImportBooks POST ───────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportBooks(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["ImportError"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(ViewInventory));
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ImportError"] = "Only .csv files are accepted.";
                return RedirectToAction(nameof(ViewInventory));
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
                return RedirectToAction(nameof(ViewInventory));
            }

            var expectedCols = new[]
            {
                "title", "author", "isbn", "accessionno", "category",
                "publishinghouse", "copyrightyear", "deweydecimal",
                "physicalfeature", "classification", "summary",
                "totalcopies", "bookcoverurl"
            };

            var headerCols = header.Split(',')
                .Select(h => h.Trim().Trim('"').ToLower().Replace(" ", ""))
                .ToArray();

            var missingCols = expectedCols.Where(e => !headerCols.Contains(e)).ToList();
            if (missingCols.Any())
            {
                TempData["ImportError"] = $"CSV is missing columns: {string.Join(", ", missingCols)}. " +
                                          "Download the template for the correct format.";
                return RedirectToAction(nameof(ViewInventory));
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

                var title = GetCol(cols, "title");
                var author = GetCol(cols, "author");
                var isbn = GetCol(cols, "isbn");
                var accessionNo = GetCol(cols, "accessionno");
                var category = GetCol(cols, "category");
                var publishingHouse = GetCol(cols, "publishinghouse");
                var copyrightYearStr = GetCol(cols, "copyrightyear");
                var deweyDecimal = GetCol(cols, "deweydecimal");
                var physicalFeature = GetCol(cols, "physicalfeature");
                var classification = GetCol(cols, "classification");
                var summary = GetCol(cols, "summary");
                var totalCopiesStr = GetCol(cols, "totalcopies");
                var bookCoverUrl = GetCol(cols, "bookcoverurl");

                if (string.IsNullOrWhiteSpace(title))
                {
                    errors.Add($"Row {rowNum}: Title is required.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(author))
                {
                    errors.Add($"Row {rowNum} ({title}): Author is required.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(totalCopiesStr) || !int.TryParse(totalCopiesStr, out var totalCopies) || totalCopies < 1)
                {
                    errors.Add($"Row {rowNum} ({title}): TotalCopies must be a positive number.");
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(isbn))
                {
                    var existingByIsbn = await _context.Books.FirstOrDefaultAsync(b => b.Isbn == isbn);
                    if (existingByIsbn != null)
                    {
                        skipped.Add($"{title} (ISBN {isbn} already exists)");
                        continue;
                    }
                }

                if (!string.IsNullOrWhiteSpace(accessionNo))
                {
                    var existingByAccession = await _context.Books.FirstOrDefaultAsync(b => b.AccessionNo == accessionNo);
                    if (existingByAccession != null)
                    {
                        skipped.Add($"{title} (AccessionNo {accessionNo} already exists)");
                        continue;
                    }
                }

                int? copyrightYear = null;
                if (!string.IsNullOrWhiteSpace(copyrightYearStr) && int.TryParse(copyrightYearStr, out var year))
                    copyrightYear = year;

                var book = new Book
                {
                    Title = title,
                    Author = author,
                    Isbn = string.IsNullOrWhiteSpace(isbn) ? null : isbn,
                    AccessionNo = string.IsNullOrWhiteSpace(accessionNo) ? null : accessionNo,
                    Category = string.IsNullOrWhiteSpace(category) ? null : category,
                    PublishingHouse = string.IsNullOrWhiteSpace(publishingHouse) ? null : publishingHouse,
                    CopyrightYear = copyrightYear,
                    DeweyDecimal = string.IsNullOrWhiteSpace(deweyDecimal) ? null : deweyDecimal,
                    PhysicalFeature = string.IsNullOrWhiteSpace(physicalFeature) ? null : physicalFeature,
                    Classification = string.IsNullOrWhiteSpace(classification) ? null : classification,
                    Summary = string.IsNullOrWhiteSpace(summary) ? null : summary,
                    TotalCopies = totalCopies,
                    AvailableCopies = totalCopies,
                    BookCoverUrl = string.IsNullOrWhiteSpace(bookCoverUrl) ? null : bookCoverUrl,
                    CreatedAt = DateTime.UtcNow
                };

                try
                {
                    _context.Books.Add(book);
                    await _context.SaveChangesAsync();
                    created++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Row {rowNum} ({title}): {ex.Message}");
                }
            }

            var parts = new List<string> { $"{created} book{(created != 1 ? "s" : "")} imported" };
            if (skipped.Any()) parts.Add($"{skipped.Count} skipped (duplicate)");
            if (errors.Any()) parts.Add($"{errors.Count} failed");

            TempData["InventorySuccess"] = string.Join(" · ", parts) + ".";

            if (errors.Any())
                TempData["ImportErrors"] = string.Join(" | ", errors.Take(10));

            return RedirectToAction(nameof(ViewInventory));
        }

        // ── SaveCoverAsync ─────────────────────────────────────────────────────
        private async Task<string?> SaveCoverAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) return null;

            var uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "book-covers");
            Directory.CreateDirectory(uploadsRoot);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsRoot, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/book-covers/{fileName}";
        }

        // ── SplitCsvLine ───────────────────────────────────────────────────────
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