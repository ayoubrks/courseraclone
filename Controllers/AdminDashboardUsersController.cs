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
    public class AdminDashboardUsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminDashboardUsersController> _logger;

        public AdminDashboardUsersController(ApplicationDbContext context, ILogger<AdminDashboardUsersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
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

                // Find the user to delete
                var userToDelete = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (userToDelete == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction("Users", "AdminDashboard");
                }

                // Prevent self-deletion
                if (userToDelete.Id == currentUser.Id)
                {
                    TempData["Error"] = "You cannot delete your own account";
                    return RedirectToAction("Users", "AdminDashboard");
                }

                // Delete the user
                _context.Users.Remove(userToDelete);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"User '{userToDelete.Username}' deleted successfully";
                return RedirectToAction("Users", "AdminDashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user with ID {UserId}", id);
                TempData["Error"] = "Error deleting user. Please try again.";
                return RedirectToAction("Users", "AdminDashboard");
            }
        }

        public async Task<IActionResult> ShowUserEditPage(int id)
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

                // Find the user to edit
                var userToEdit = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (userToEdit == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction("Users", "AdminDashboard");
                }

                ViewBag.CurrentUser = currentUser;
                return View("../AdminDashboard/Users/EditUser", userToEdit);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit page for user with ID {UserId}", id);
                TempData["Error"] = "Error loading user edit page";
                return RedirectToAction("Users", "AdminDashboard");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditUser(int id, string username, string email)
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

                // Find the user to edit
                var userToEdit = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (userToEdit == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction("Users", "AdminDashboard");
                }

                // Validate input
                if (string.IsNullOrWhiteSpace(username))
                {
                    TempData["Error"] = "Username is required";
                    ViewBag.CurrentUser = currentUser;
                    return View("../AdminDashboard/Users/EditUser", userToEdit);
                }

                if (string.IsNullOrWhiteSpace(email))
                {
                    TempData["Error"] = "Email is required";
                    ViewBag.CurrentUser = currentUser;
                    return View("../AdminDashboard/Users/EditUser", userToEdit);
                }

                // Check if email is already used by another user
                var existingUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == email && u.Id != id);

                if (existingUser != null)
                {
                    TempData["Error"] = "Email is already in use by another user";
                    ViewBag.CurrentUser = currentUser;
                    return View("../AdminDashboard/Users/EditUser", userToEdit);
                }

                // Update user
                userToEdit.Username = username.Trim();
                userToEdit.Email = email.Trim();
                await _context.SaveChangesAsync();

                TempData["Success"] = $"User '{userToEdit.Username}' updated successfully";
                return RedirectToAction("Users", "AdminDashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user with ID {UserId}", id);
                TempData["Error"] = "Error updating user. Please try again.";
                return RedirectToAction("Users", "AdminDashboard");
            }
        }
    }
}
