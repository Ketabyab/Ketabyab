using Ketabyab.Models.DatabaseContext;
using Ketabyab.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Ketabyab.Controllers
{
    public class AccountController : Controller
    {
        private readonly MyDbContext _context;

        public AccountController(MyDbContext context)
        {
            _context = context;
        }

        // ------------------ Register ------------------
        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Register([FromForm] string username, [FromForm] string email, [FromForm] string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "همه فیلدها الزامی هستند.";
                return View();
            }

            if (_context.Users.Any(u => u.Email == email))
            {
                ViewBag.Error = "این ایمیل قبلاً ثبت شده است.";
                return View();
            }

            var user = new User
            {
                FullName = username,
                Email = email,
                PasswordHash = HashPassword(password) // هش ساده
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("Username", user.FullName);

            return RedirectToAction("Profile");
        }

        // ------------------ Login ------------------
        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login([FromForm] string email, [FromForm] string password)
        {
            string hashedPassword = HashPassword(password);

            var user = _context.Users.FirstOrDefault(u => u.Email == email && u.PasswordHash == hashedPassword);
            if (user == null)
            {
                ViewBag.Error = "ایمیل یا رمز عبور اشتباه است.";
                return View();
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("Username", user.FullName);

            return RedirectToAction("Profile");
        }

        // ------------------ Profile ------------------
        // داخل AccountController
        public IActionResult Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = _context.Users
                .Include(u => u.FavoriteBook)
                    .ThenInclude(f => f.Book)
                        .ThenInclude(b => b.Author)
                .Include(u => u.FavoriteBook)
                    .ThenInclude(f => f.Book)
                        .ThenInclude(b => b.Publisher)
                .FirstOrDefault(u => u.Id == userId);

            return View(user);
        }


        // ------------------ Logout ------------------
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ------------------ Update Profile ------------------
        [HttpPost]
        public async Task<IActionResult> UpdateProfile([FromForm] string fullName, [FromForm] string email, [FromForm] string password)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
                return RedirectToAction("Login");

            // آپدیت اطلاعات
            if (!string.IsNullOrEmpty(fullName))
                user.FullName = fullName;

            if (!string.IsNullOrEmpty(email))
                user.Email = email;

            if (!string.IsNullOrEmpty(password))
                user.PasswordHash = HashPassword(password);

            await _context.SaveChangesAsync();

            // آپدیت session
            HttpContext.Session.SetString("Username", user.FullName);

            TempData["Success"] = "اطلاعات با موفقیت ذخیره شد!";
            return RedirectToAction("Profile");
        }

        // ------------------ Helper: Hash Password ------------------
        private string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }
}
