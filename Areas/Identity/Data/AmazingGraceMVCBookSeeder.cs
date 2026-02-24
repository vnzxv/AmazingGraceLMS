using AmazingGraceMVC.Data;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Areas.Identity.Data
{
    public class AmazingGraceBookSeeder
    {
        private readonly AmazingGraceMVCContext _context;

        public AmazingGraceBookSeeder(AmazingGraceMVCContext context)
        {
            _context = context;
        }
        public async Task SeedBooksAsync()
        {
            if (await _context.Books.AnyAsync())
                return;
        }
    }
}
