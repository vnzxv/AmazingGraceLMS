using AmazingGraceMVC.Data;
using AmazingGraceMVC.Areas.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using AmazingGraceMVC.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AmazingGraceMVCContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDefaultIdentity<AmazingGraceMVCUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedEmail = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AmazingGraceMVCContext>();
builder.Services.AddScoped<AmazingGraceBookSeeder>();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.IsEssential = true;
});
Console.WriteLine(builder.Configuration.GetConnectionString("DefaultConnection")); 
var app = builder.Build();
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;

        try
        {
            var seeder = services.GetRequiredService<AmazingGraceBookSeeder>();
            await seeder.SeedBooksAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Seeding error: {ex.Message}");
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        string[] roles = { "Student", "Staff", "Admin", "Librarian" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}"
    //pattern: "{controller=Admin}/{action=Index}/{id?}"
    //pattern: "{controller=Account}/{action=Selection}/{id?}"
    //pattern: "{controller=Librarian}/{action=Index}/{id?}"
);
// Enables /Identity/Account/Register, /Login, etc.
app.MapRazorPages();

app.Run();
