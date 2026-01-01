using FakeCoursera.Data;
using FakeCoursera.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

namespace FakeCoursera.Controllers
{
    [Authorize]
    public class AdminDashboardCertificatesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminDashboardCertificatesController> _logger;

        public AdminDashboardCertificatesController(ApplicationDbContext context, ILogger<AdminDashboardCertificatesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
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

                ViewBag.CurrentUser = currentUser;

                var certificates = await _context.Certificates
                    .Include(c => c.Course)
                    .Include(c => c.User)
                    .OrderByDescending(c => c.IssuedDate)
                    .Select(c => new CertificateListItemViewModel
                    {
                        Id = c.Id,
                        CertificateUrl = c.CertificateUrl,
                        IssuedDate = c.IssuedDate,
                        CourseTitle = c.Course.Title,
                        UserName = c.User.Username
                    })
                    .ToListAsync();

                return View("../AdminDashboard/Certificates/Certificates", certificates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificates page");
                TempData["Error"] = "Unable to load certificates.";
                return RedirectToAction("Manage", "AdminDashboard");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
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

                var certificate = await _context.Certificates
                    .Include(c => c.Course)
                    .Include(c => c.User)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (certificate == null)
                {
                    TempData["Error"] = "Certificate not found.";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.CurrentUser = currentUser;

                var viewModel = new CertificateEditViewModel
                {
                    Id = certificate.Id,
                    CertificateUrl = certificate.CertificateUrl,
                    IssuedDate = certificate.IssuedDate,
                    CourseTitle = certificate.Course.Title,
                    UserName = certificate.User.Username
                };

                return View("../AdminDashboard/Certificates/Edit", viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificate for editing");
                TempData["Error"] = "Unable to load the certificate.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CertificateEditViewModel viewModel)
        {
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

            ViewBag.CurrentUser = currentUser;

            if (!ModelState.IsValid)
            {
                return View("../AdminDashboard/Certificates/Edit", viewModel);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var certificate = await _context.Certificates
                    .FirstOrDefaultAsync(c => c.Id == viewModel.Id);

                if (certificate == null)
                {
                    TempData["Error"] = "Certificate not found.";
                    return RedirectToAction(nameof(Index));
                }

                certificate.CertificateUrl = viewModel.CertificateUrl.Trim();
                certificate.IssuedDate = viewModel.IssuedDate;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Certificate updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error updating certificate");
                TempData["Error"] = "An error occurred while updating the certificate.";
                ViewBag.CurrentUser = currentUser;
                return View("../AdminDashboard/Certificates/Edit", viewModel);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var certificate = await _context.Certificates
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (certificate == null)
                {
                    TempData["Error"] = "Certificate not found.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Certificates.Remove(certificate);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Certificate deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error deleting certificate");
                TempData["Error"] = "An error occurred while deleting the certificate.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
