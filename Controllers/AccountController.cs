using Microsoft.AspNetCore.Mvc;
using FirebaseAdmin.Auth;
using FakeCoursera.Data;
using FakeCoursera.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using FakeCoursera.Services;
using FakeCoursera.Models.ViewModels;

namespace FakeCoursera.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ICourseService _courseService;

        public AccountController(ApplicationDbContext db, ICourseService courseService)
        {
            _db = db;
            _courseService = courseService;
        }


        // User Login , Checks if this user is authenticated and goes to User Dashboard action
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard"); // to dashboard not profile
            }
            return View();
        }  
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////

        // Admin Login , Checks if this user is authenticated and goes to Admin Dashboard action
        [HttpGet]
        public IActionResult LoginAdmin()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("AdminDashboard");
            }
            return View();
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        // Admin Dashboard , it retrieves neccesarry data , and goes to adminDashboard Page
        [Authorize]
        public async Task<IActionResult> AdminDashboard()
        {
            // Get the Firebase UID from the user's claims
            var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Get user data from database
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
            
            // Check if user exists and is an admin
            if (user == null || !(user is Admin))
            {
                // User doesn't have admin access
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "You do not have admin access. This incident has been logged.";
                return RedirectToAction("LoginAdmin");
            }
            
            // Get dashboard statistics
            ViewBag.TotalCourses = await _db.Courses.CountAsync();
            ViewBag.TotalModules = await _db.Modules.CountAsync();
            ViewBag.TotalLessons = await _db.Lessons.CountAsync();
            ViewBag.TotalUsers = await _db.Users.CountAsync();
            ViewBag.TotalQuizzes = await _db.Quizzes.CountAsync();
            ViewBag.TotalQuestions = await _db.Questions.CountAsync();
            ViewBag.TotalAnswers = await _db.Answers.CountAsync();
            ViewBag.TotalCertificates = await _db.Certificates.CountAsync();
            
            // Quiz and performance statistics
            ViewBag.TotalQuizAttempts = await _db.QuizAttempts.CountAsync();
            ViewBag.AverageQuizScore = ViewBag.TotalQuizAttempts > 0 ? await _db.QuizAttempts.AverageAsync(qa => qa.Score) : 0;
            ViewBag.QuizPassRate = ViewBag.TotalQuizAttempts > 0 ? (await _db.QuizAttempts.Where(qa => qa.Passed).CountAsync() * 100.0 / ViewBag.TotalQuizAttempts) : 0;
            
            // Progress and engagement statistics
            ViewBag.TotalCourseProgress = await _db.CourseProgresses.CountAsync();
            ViewBag.TotalLessonCompletions = await _db.LessonProgresses.Where(lp => lp.IsCompleted).CountAsync();
            ViewBag.TotalModuleCompletions = await _db.ModuleProgresses.Where(mp => mp.IsCompleted).CountAsync();
            ViewBag.AverageCourseProgress = ViewBag.TotalCourseProgress > 0 ? await _db.CourseProgresses.AverageAsync(cp => cp.ProgressPercentage) : 0;
            
            // Get recent activity data
            ViewBag.RecentCourses = await _db.Courses
                .OrderByDescending(c => c.Id)
                .Take(5)
                .ToListAsync();
            ViewBag.RecentUsers = await _db.Users
                .OrderByDescending(u => u.Id)
                .Take(5)
                .ToListAsync();
            ViewBag.RecentCertificates = await _db.Certificates
                .Include(c => c.User)
                .OrderByDescending(c => c.Id)
                .Take(5)
                .ToListAsync();
            ViewBag.RecentQuizAttempts = await _db.QuizAttempts
                .Include(qa => qa.User)
                .Include(qa => qa.Quiz)
                .OrderByDescending(qa => qa.DateTaken)
                .Take(5)
                .ToListAsync();
            
            ViewBag.IsAdmin = true;
            return View(user);
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////

        // Admin Profile , it retrieves neccesarry data , and goes to adminProfile Page
        [Authorize]
        public async Task<IActionResult> AdminProfile()
        {
            // Get the Firebase UID from the user's claims
            var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Get user data from database
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
            
            // Check if user exists and is an admin
            if (user == null || !(user is Admin))
            {
                // User doesn't have admin access
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "You do not have admin access. This incident has been logged.";
                return RedirectToAction("LoginAdmin");
            }
            
            ViewBag.IsAdmin = true;
            return View("AdminProfile", user);
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        // User Dashboard , it retrieves neccesarry data , and goes to  user Dashboard Page
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            // Get the Firebase UID from the user's claims
            var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Get user data from database
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
            if (user == null)
            {
                // If user not found in DB but is authenticated, create a new user record
                var firebaseUser = await FirebaseAuth.DefaultInstance.GetUserAsync(firebaseUid);
                user = new User 
                { 
                    FirebaseUid = firebaseUid,
                    Username = firebaseUser.DisplayName,
                    Email = firebaseUser.Email
                };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();
            }

            var dashboard = await _courseService.GetUserDashboardAsync(firebaseUid!);

            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = dashboard.Username,
                ActiveTab = "dashboard",
                HasCertificates = dashboard.CertificatesCount > 0
            };

            return View(dashboard);
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        // Profile  , retrieve the data of the Connected user , and goes to the Profile Page 
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            // Get the Firebase UID from the user's claims
            var firebaseUid = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Get user data from database
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
            if (user == null)
            {
                // If user not found in DB but is authenticated, create a new user record
                var firebaseUser = await FirebaseAuth.DefaultInstance.GetUserAsync(firebaseUid);
                user = new User 
                { 
                    FirebaseUid = firebaseUid,
                    Username = firebaseUser.DisplayName,
                    Email = firebaseUser.Email
                };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();
            }
            return View(user);
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        // Google Connect , it takes the token from the Google Sign In , and creates a new user in the database 
        [HttpPost]
        public async Task<IActionResult> GoogleConnect([FromBody] GoogleConnectRequest request)
        {
            try
            {
                var decoded = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(request.Token);
                var uid = decoded.Uid;
                var email = decoded.Claims.GetValueOrDefault("email", "")?.ToString() ?? string.Empty;
                var name = decoded.Claims.GetValueOrDefault("name", "")?.ToString() ?? string.Empty;

                var user = await _db.Users.FirstOrDefaultAsync(u => u.FirebaseUid == uid);
                if (user == null)
                {
                    user = new User { FirebaseUid = uid, Username = name, Email = email };
                    _db.Users.Add(user);
                }
                else
                {
                    user.Username = name;
                    user.Email = email;
                }
                await _db.SaveChangesAsync();

                // Create the authentication cookie
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, uid),
                    new Claim(ClaimTypes.Name, name),
                    new Claim(ClaimTypes.Email, email)
                };

                var claimsIdentity = new ClaimsIdentity(
                    claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    AllowRefresh = true,
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return Ok();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        // Logout , it logs out the user , and redirects to the Login Action 
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
        /////////////////////////////////////////////////////////////////////////////////////////////////////////////


        
        public class GoogleConnectRequest
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}