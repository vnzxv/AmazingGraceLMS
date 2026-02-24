using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.ViewModels;
//using AmazingGraceMVC.Models.Account;  // ✅ ADDED - for RegistrationViewModel
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmazingGraceMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AmazingGraceMVCUser> _signInManager;
        private readonly UserManager<AmazingGraceMVCUser> _userManager;

        public AccountController(
            SignInManager<AmazingGraceMVCUser> signInManager,
            UserManager<AmazingGraceMVCUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // ── LOGIN ──────────────────────────────────────────────
        [HttpGet]
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(string.Empty, "Please enter your email.");
                return View(model);
            }

            // ── Robust user lookup with null-safe fallback ──
            var user = await _userManager.FindByEmailAsync(email);

            // Fallback: query raw Email column directly (null-safe)
            if (user == null)
            {
                var emailLower = email.ToLower();
                user = await _userManager.Users
                    .Where(u => u.Email != null && u.Email.ToLower() == emailLower)
                    .FirstOrDefaultAsync();
            }

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "No account found for that email.");
                return View(model);
            }

            // ── Auto-heal EmailConfirmed if needed ──
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await _userManager.UpdateAsync(user);
            }

            // ── Attempt sign-in ──
            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, isPersistent: false, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                var roles = await _userManager.GetRolesAsync(user);

                if (roles.Contains("Admin"))
                    return RedirectToAction("Index", "Admin");

                if (roles.Contains("Librarian"))
                    return RedirectToAction("ViewInventory", "Inventory");  // ✅ FIXED

                if (roles.Contains("Student"))
                    return RedirectToAction("Index", "Student");

                // Fallback for unassigned roles
                return RedirectToAction("Index", "Home");
            }

            if (result.IsNotAllowed)
                ModelState.AddModelError(string.Empty, "Sign-in not allowed. Contact your administrator.");
            else if (result.IsLockedOut)
                ModelState.AddModelError(string.Empty, "This account is locked. Try again later.");
            else if (result.RequiresTwoFactor)
                ModelState.AddModelError(string.Empty, "Two-factor authentication required.");
            else
                ModelState.AddModelError(string.Empty, "Incorrect password.");

            return View(model);
        }

        // ── LOGOUT ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public async Task<IActionResult> CheckUserID(string userID)
        {
            var exists = await _userManager.Users.AnyAsync(u => u.UserID == userID);
            return Json(!exists); // returns true if available, false if taken
        }

        // ── CREATE ACCOUNT (GET) ───────────────────────────────
        [HttpGet]
        public IActionResult CreateAccount()
        {
            var model = new RegistrationViewModel
            {
                UserType = "Student"  // Default to Student since only students can self-register
            };
            return View(model);
        }

        // ── CREATE ACCOUNT (POST) ──────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccount(RegistrationViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Check if UserID already exists
            var existingUser = await _userManager.Users.AnyAsync(u => u.UserID == model.UserID);
            if (existingUser)
            {
                ModelState.AddModelError("UserID", "This ID number is already registered.");
                return View(model);
            }

            var user = new AmazingGraceMVCUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true,
                UserID = model.UserID,           
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                LastName = model.LastName,
                UserType = "Student",            
                Birthday = model.Birthday,       
                GradeLevel = model.GradeLevel,   
                Section = model.Section          
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                // ✅ Assign Student role
                await _userManager.AddToRoleAsync(user, "Student");

                // ✅ Sign them in automatically
                await _signInManager.SignInAsync(user, isPersistent: false);

                // ✅ Redirect to Student dashboard
                return RedirectToAction("Index", "Student");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }
    }
}