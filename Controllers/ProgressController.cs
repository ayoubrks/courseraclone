using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FakeCoursera.Data;
using System.Linq;

namespace FakeCoursera.Controllers
{
    [Authorize]   // blocks anonymous users
    public class ProgressController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ProgressController(ApplicationDbContext db) => _db = db;

        public IActionResult Dashboard()
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
            var user   = _db.Users.Find(userId)!;

            ViewBag.UserName   = user.Username;
            ViewBag.Courses    = user.EnrolledCourses.ToList();
            return View();
        }
    }
}