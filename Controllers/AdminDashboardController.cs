using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FakeCoursera.Data;
using FakeCoursera.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace FakeCoursera.Controllers
{
    [Authorize]
    public class AdminDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminDashboardController> _logger;

        public AdminDashboardController(ApplicationDbContext context, ILogger<AdminDashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Manage()
        {
            try
            {
                // Get current user from Firebase UID
                var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(firebaseUid))
                {
                    return RedirectToAction("Login", "Account");
                }

                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get counts for each model type
                var modelCounts = new Dictionary<string, int>
                {
                    ["Users"] = await _context.Users.CountAsync(),
                    ["Courses"] = await _context.Courses.CountAsync(),
                    ["Modules"] = await _context.Modules.CountAsync(),
                    ["Lessons"] = await _context.Lessons.CountAsync(),
                    ["Quizzes"] = await _context.Quizzes.CountAsync(),
                    ["Questions"] = await _context.Questions.CountAsync(),
                    ["Answers"] = await _context.Answers.CountAsync(),
                    ["Certificates"] = await _context.Certificates.CountAsync(),
                    ["QuizAttempts"] = await _context.QuizAttempts.CountAsync()
                };

                ViewBag.ModelCounts = modelCounts;
                return View(currentUser);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading manage page");
                TempData["Error"] = "Error loading manage page";
                return RedirectToAction("AdminDashboard", "Account");
            }
        }

        public async Task<IActionResult> Users()
        {
            try
            {
                // Get current user from Firebase UID
                var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(firebaseUid))
                {
                    return RedirectToAction("Login", "Account");
                }

                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get all users
                var users = await _context.Users
                    .OrderByDescending(u => u.Id)
                    .ToListAsync();

                ViewBag.CurrentUser = currentUser;
                return View("Users/Users", users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users page");
                TempData["Error"] = "Error loading users page";
                return RedirectToAction("Manage");
            }
        }

        public async Task<IActionResult> Courses()
        {
            try
            {
                // Get current user from Firebase UID
                var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(firebaseUid))
                {
                    return RedirectToAction("Login", "Account");
                }

                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get all courses with related data for display
                var courses = await _context.Courses
                    .Include(c => c.Modules)
                    .Include(c => c.EnrolledUsers)
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();

                ViewBag.CurrentUser = currentUser;
                return View("Courses/Courses", courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading courses page");
                TempData["Error"] = "Error loading courses page";
                return RedirectToAction("Manage");
            }
        }

        [HttpGet]
        public IActionResult Certificates()
        {
            return RedirectToAction("Index", "AdminDashboardCertificates");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
