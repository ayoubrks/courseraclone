using System.Collections.Generic;
using System.Threading.Tasks;
using FakeCoursera.Models.ViewModels;

namespace FakeCoursera.Services
{
    public interface ICourseService
    {
        Task<UserDashboardViewModel> GetUserDashboardAsync(string firebaseUid);
        Task<UserCoursesIndexViewModel> GetUserCoursesIndexAsync(string firebaseUid);
        Task<UserCourseDetailViewModel?> GetCourseDetailAsync(string firebaseUid, int courseId);
        Task<LessonDetailViewModel?> GetLessonAsync(string firebaseUid, int courseId, int lessonId);
        Task<bool> MarkLessonCompletedAsync(string firebaseUid, int courseId, int lessonId);
        Task<bool> EnrollAsync(string firebaseUid, int courseId);
        Task<QuizViewModel?> GetQuizAsync(string firebaseUid, int courseId);
        Task<QuizResultViewModel?> SubmitQuizAsync(string firebaseUid, int courseId, IDictionary<int, int> answers);
    }
}
