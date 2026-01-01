using System.Threading.Tasks;
using FakeCoursera.Models;

namespace FakeCoursera.Services
{
    public interface ICertificateService
    {
        Task<Certificate> GenerateCertificateAsync(int userId, int courseId, int score);
    }
}
