using System;
using System.Threading.Tasks;
using FakeCoursera.Data;
using FakeCoursera.Helpers;
using FakeCoursera.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;

namespace FakeCoursera.Services
{
    public class CertificateService : ICertificateService
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _environment;

        public CertificateService(ApplicationDbContext db, IWebHostEnvironment environment)
        {
            _db = db;
            _environment = environment;
        }

        public async Task<Certificate> GenerateCertificateAsync(int userId, int courseId, int score)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId);

            if (user == null || course == null)
            {
                throw new InvalidOperationException("Cannot generate certificate for missing user or course.");
            }

            var existingCertificate = await _db.Certificates
                .FirstOrDefaultAsync(c => c.UserId == userId && c.CourseId == courseId);

            if (existingCertificate != null)
            {
                return existingCertificate;
            }

            var issuedDate = DateTime.UtcNow;
            var relativePath = PdfGenerator.GenerateCourseCertificate(
                _environment.WebRootPath,
                user.Username,
                course.Title,
                issuedDate,
                score);

            var certificate = new Certificate
            {
                UserId = userId,
                CourseId = courseId,
                IssuedDate = issuedDate,
                CertificateUrl = "/" + relativePath.TrimStart('/')
            };

            _db.Certificates.Add(certificate);
            await _db.SaveChangesAsync();

            return certificate;
        }
    }
}
