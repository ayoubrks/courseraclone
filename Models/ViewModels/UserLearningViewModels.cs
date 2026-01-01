using System.Collections.Generic;

namespace FakeCoursera.Models.ViewModels
{
    public class CourseProgressSummaryViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public bool IsCompleted { get; set; }
        public bool QuizPassed { get; set; }
        public int TotalLessons { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalModules { get; set; }
        public int CompletedModules { get; set; }
        public string? CertificateUrl { get; set; }
    }

    public class UserDashboardViewModel
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalEnrolled { get; set; }
        public int CompletedCourses { get; set; }
        public int InProgressCourses { get; set; }
        public int CertificatesCount { get; set; }
        public IReadOnlyList<CourseProgressSummaryViewModel> Courses { get; set; } = new List<CourseProgressSummaryViewModel>();
        public IReadOnlyList<CourseProgressSummaryViewModel> RecommendedCourses { get; set; } = new List<CourseProgressSummaryViewModel>();
    }

    public class CourseCardViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public bool IsEnrolled { get; set; }
        public bool IsCompleted { get; set; }
        public bool QuizPassed { get; set; }
        public string? CertificateUrl { get; set; }
    }

    public class UserCoursesIndexViewModel
    {
        public string Username { get; set; } = string.Empty;
        public IReadOnlyList<CourseCardViewModel> Courses { get; set; } = new List<CourseCardViewModel>();
    }

    public class LessonSummaryViewModel
    {
        public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
    }

    public class ModuleDetailViewModel
    {
        public int ModuleId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public bool IsCompleted { get; set; }
        public IReadOnlyList<LessonSummaryViewModel> Lessons { get; set; } = new List<LessonSummaryViewModel>();
    }

    public class UserCourseDetailViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public bool IsEnrolled { get; set; }
        public bool QuizPassed { get; set; }
        public string? CertificateUrl { get; set; }
        public IReadOnlyList<ModuleDetailViewModel> Modules { get; set; } = new List<ModuleDetailViewModel>();
        public bool HasQuiz { get; set; }
        public int PassingScore { get; set; }
    }

    public class LessonDetailViewModel
    {
        public int CourseId { get; set; }
        public int LessonId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string ModuleTitle { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? Content { get; set; }
        public string? AttachmentUrl { get; set; }
        public bool IsCompleted { get; set; }
        public LessonSummaryViewModel? NextLesson { get; set; }
    }

    public class QuizQuestionViewModel
    {
        public int QuestionId { get; set; }
        public string Text { get; set; } = string.Empty;
        public IReadOnlyList<QuizAnswerOptionViewModel> Answers { get; set; } = new List<QuizAnswerOptionViewModel>();
    }

    public class QuizAnswerOptionViewModel
    {
        public int AnswerId { get; set; }
        public string Text { get; set; } = string.Empty;
    }

    public class QuizViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int PassingScore { get; set; }
        public IReadOnlyList<QuizQuestionViewModel> Questions { get; set; } = new List<QuizQuestionViewModel>();
    }

    public class QuizResultViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int Score { get; set; }
        public bool Passed { get; set; }
        public int PassingScore { get; set; }
        public string? CertificateUrl { get; set; }
    }

    public class UserNavbarViewModel
    {
        public string Username { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = string.Empty;
        public bool HasCertificates { get; set; }
    }
}
