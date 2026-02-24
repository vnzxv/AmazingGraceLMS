using AmazingGraceMVC.Areas.Identity.Data;
using AmazingGraceMVC.Models.ViewModels;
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
        // Sa Login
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

            var user = await _userManager.FindByEmailAsync(email);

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

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await _userManager.UpdateAsync(user);
            }

            // Sign in ito
            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, isPersistent: false, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                var roles = await _userManager.GetRolesAsync(user);

                if (roles.Contains("Admin"))
                    return RedirectToAction("Index", "Admin");

                if (roles.Contains("Librarian"))
                    return RedirectToAction("Index", "Librarian");

                if (roles.Contains("Student"))
                    return RedirectToAction("Index", "Student");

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
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
        public IActionResult Selection() => View();

        [HttpGet]
        public IActionResult CreateAccount(string type)
        {
            var model = new RegistrationViewModel
            {
                UserType = string.IsNullOrEmpty(type) ? "Student" : type
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccount(RegistrationViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new AmazingGraceMVCUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true,
                UserID = model.UserID,
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                LastName = model.LastName,
                UserType = model.UserType,
                Birthday = model.Birthday,
                GradeLevel = model.GradeLevel,
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                var role = model.UserType == "Student" ? "Student" : "Staff";
                await _userManager.AddToRoleAsync(user, role);

                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Selection", "Account");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }
    }
}