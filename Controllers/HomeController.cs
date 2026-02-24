using System.Diagnostics;
using AmazingGraceMVC.Models;
using AmazingGraceMVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace AmazingGraceMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
         // Fields for recommender
        private readonly RecommenderAgent _agent;
        private readonly string[] _allBookIds;
        private readonly string[] _allCategories;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Privacy()
        {
            return View();
        }
        public IActionResult Login()
        {
            return View("~/Views/Account/Login.cshtml"); 
        }
        public IActionResult Register()
        {
            
            return View("~/Views/Account/Register.cshtml");
        }
        public IActionResult LibrarianLogin()
        {
            return View("~/Views/Account/LibrarianLogin.cshtml");
        }
        public IActionResult LibrarianRegister()
        {
            return View("~/Views/Account/LibrarianRegister.cshtml");
        }
        public IActionResult AdminLogin()
        {
            return View("~/Views/Account/AdminLogin.cshtml");
        }
        public IActionResult AdminRegister()
        {
            return View("~/Views/Account/AdminRegister.cshtml");
        }
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
