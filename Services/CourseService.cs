using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FakeCoursera.Data;
using FakeCoursera.Models;
using FakeCoursera.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FakeCoursera.Services
{
    public class CourseService : ICourseService
    {
        private readonly ApplicationDbContext _db;
        private readonly ICertificateService _certificateService;

        public CourseService(ApplicationDbContext db, ICertificateService certificateService)
        {
            _db = db;
            _certificateService = certificateService;
        }

        public async Task<UserDashboardViewModel> GetUserDashboardAsync(string firebaseUid)
        {
            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                    .ThenInclude(c => c.Modules)
                        .ThenInclude(m => m.Lessons)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                throw new InvalidOperationException("User not found for dashboard generation.");
            }

            var courseIds = user.EnrolledCourses.Select(c => c.Id).ToList();

            var courseProgressDict = await _db.CourseProgresses
                .Where(cp => cp.UserId == user.Id && courseIds.Contains(cp.CourseId))
                .ToDictionaryAsync(cp => cp.CourseId);

            var lessonProgresses = await _db.LessonProgresses
                .Include(lp => lp.Lesson)
                    .ThenInclude(l => l.Module)
                .Where(lp => lp.UserId == user.Id && courseIds.Contains(lp.Lesson.Module.CourseId))
                .ToListAsync();

            var completedLessonIds = lessonProgresses
                .Where(lp => lp.IsCompleted)
                .Select(lp => lp.LessonId)
                .ToHashSet();

            var certificates = await _db.Certificates
                .Where(c => c.UserId == user.Id && courseIds.Contains(c.CourseId))
                .ToDictionaryAsync(c => c.CourseId);

            var courses = new List<CourseProgressSummaryViewModel>();

            foreach (var course in user.EnrolledCourses)
            {
                var totalLessons = course.Modules.Sum(m => m.Lessons.Count);
                var completedLessons = course.Modules
                    .SelectMany(m => m.Lessons)
                    .Count(l => completedLessonIds.Contains(l.Id));

                var totalModules = course.Modules.Count;
                var completedModules = course.Modules
                    .Count(m => m.Lessons.Count > 0 && m.Lessons.All(l => completedLessonIds.Contains(l.Id)));

                courseProgressDict.TryGetValue(course.Id, out var courseProgress);

                var progressPercentage = courseProgress?.ProgressPercentage
                    ?? (totalLessons == 0 ? 0 : (int)Math.Round((double)completedLessons / totalLessons * 100));

                progressPercentage = Math.Clamp(progressPercentage, 0, 100);

                courses.Add(new CourseProgressSummaryViewModel
                {
                    CourseId = course.Id,
                    Title = course.Title,
                    Description = course.Description,
                    Category = course.Category,
                    Level = course.Level,
                    ProgressPercentage = progressPercentage,
                    IsCompleted = progressPercentage >= 100,
                    QuizPassed = courseProgress?.QuizPassed ?? false,
                    TotalLessons = totalLessons,
                    CompletedLessons = completedLessons,
                    TotalModules = totalModules,
                    CompletedModules = completedModules,
                    CertificateUrl = certificates.TryGetValue(course.Id, out var certificate)
                        ? certificate.CertificateUrl
                        : null
                });
            }

            var recommendedCourses = await _db.Courses
                .Where(c => !courseIds.Contains(c.Id))
                .OrderBy(c => c.Id)
                .Take(4)
                .Select(c => new CourseProgressSummaryViewModel
                {
                    CourseId = c.Id,
                    Title = c.Title,
                    Description = c.Description,
                    Category = c.Category,
                    Level = c.Level,
                    ProgressPercentage = 0,
                    IsCompleted = false,
                    QuizPassed = false,
                    TotalLessons = c.Modules.Sum(m => m.Lessons.Count),
                    CompletedLessons = 0,
                    TotalModules = c.Modules.Count,
                    CompletedModules = 0,
                    CertificateUrl = null
                })
                .ToListAsync();

            var completedCourses = courses.Count(c => c.IsCompleted);
            var inProgressCourses = courses.Count(c => c.ProgressPercentage > 0 && c.ProgressPercentage < 100);

            return new UserDashboardViewModel
            {
                Username = user.Username,
                Email = user.Email,
                TotalEnrolled = courses.Count,
                CompletedCourses = completedCourses,
                InProgressCourses = inProgressCourses,
                CertificatesCount = certificates.Count,
                Courses = courses,
                RecommendedCourses = recommendedCourses
            };
        }

        public async Task<UserCoursesIndexViewModel> GetUserCoursesIndexAsync(string firebaseUid)
        {
            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                throw new InvalidOperationException("User not found for course catalog retrieval.");
            }

            var enrolledCourseIds = user.EnrolledCourses.Select(c => c.Id).ToHashSet();

            var courseProgressDict = await _db.CourseProgresses
                .Where(cp => cp.UserId == user.Id)
                .ToDictionaryAsync(cp => cp.CourseId);

            var certificates = await _db.Certificates
                .Where(c => c.UserId == user.Id)
                .ToDictionaryAsync(c => c.CourseId);

            var courses = await _db.Courses
                .Include(c => c.Modules)
                    .ThenInclude(m => m.Lessons)
                .OrderBy(c => c.Title)
                .ToListAsync();

            var courseCards = courses.Select(course =>
            {
                var isEnrolled = enrolledCourseIds.Contains(course.Id);
                courseProgressDict.TryGetValue(course.Id, out var courseProgress);
                certificates.TryGetValue(course.Id, out var certificate);

                var progress = isEnrolled ? Math.Clamp(courseProgress?.ProgressPercentage ?? 0, 0, 100) : 0;
                var quizPassed = courseProgress?.QuizPassed ?? false;

                return new CourseCardViewModel
                {
                    CourseId = course.Id,
                    Title = course.Title,
                    Description = course.Description,
                    Category = course.Category,
                    Level = course.Level,
                    ProgressPercentage = progress,
                    IsEnrolled = isEnrolled,
                    IsCompleted = progress >= 100,
                    QuizPassed = quizPassed,
                    CertificateUrl = certificate?.CertificateUrl
                };
            }).ToList();

            return new UserCoursesIndexViewModel
            {
                Username = user.Username,
                Courses = courseCards
            };
        }

        public async Task<UserCourseDetailViewModel?> GetCourseDetailAsync(string firebaseUid, int courseId)
        {
            var course = await _db.Courses
                .Include(c => c.Modules)
                    .ThenInclude(m => m.Lessons)
                .Include(c => c.Quiz)
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
            {
                return null;
            }

            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                return null;
            }

            var isEnrolled = user.EnrolledCourses.Any(c => c.Id == courseId);

            var courseProgress = await _db.CourseProgresses
                .FirstOrDefaultAsync(cp => cp.UserId == user.Id && cp.CourseId == courseId);

            var certificate = await _db.Certificates
                .FirstOrDefaultAsync(c => c.UserId == user.Id && c.CourseId == courseId);

            var completedLessonIds = await _db.LessonProgresses
                .Where(lp => lp.UserId == user.Id && lp.IsCompleted && lp.Lesson.Module.CourseId == courseId)
                .Select(lp => lp.LessonId)
                .ToListAsync();

            var completedLessonSet = completedLessonIds.ToHashSet();

            var modules = course.Modules
                .OrderBy(m => m.Id)
                .Select(module => new ModuleDetailViewModel
                {
                    ModuleId = module.Id,
                    Title = module.Title,
                    ProgressPercentage = module.Lessons.Count == 0
                        ? 0
                        : (int)Math.Round((double)module.Lessons.Count(l => completedLessonSet.Contains(l.Id)) / module.Lessons.Count * 100),
                    IsCompleted = module.Lessons.Count > 0 && module.Lessons.All(l => completedLessonSet.Contains(l.Id)),
                    Lessons = module.Lessons
                        .OrderBy(l => l.Id)
                        .Select(lesson => new LessonSummaryViewModel
                        {
                            LessonId = lesson.Id,
                            Title = lesson.Title,
                            IsCompleted = completedLessonSet.Contains(lesson.Id)
                        })
                        .ToList()
                })
                .ToList();

            var totalLessons = course.Modules.Sum(m => m.Lessons.Count);
            var completedLessons = completedLessonSet.Count;
            var progressPercentage = Math.Clamp(courseProgress?.ProgressPercentage
                ?? (totalLessons == 0 ? 0 : (int)Math.Round((double)completedLessons / totalLessons * 100)), 0, 100);

            return new UserCourseDetailViewModel
            {
                CourseId = course.Id,
                Title = course.Title,
                Description = course.Description,
                Category = course.Category,
                Level = course.Level,
                ProgressPercentage = progressPercentage,
                IsEnrolled = isEnrolled,
                QuizPassed = courseProgress?.QuizPassed ?? false,
                CertificateUrl = certificate?.CertificateUrl,
                Modules = modules,
                HasQuiz = course.Quiz != null,
                PassingScore = course.Quiz?.PassingScore ?? 0
            };
        }

        public async Task<LessonDetailViewModel?> GetLessonAsync(string firebaseUid, int courseId, int lessonId)
        {
            var lesson = await _db.Lessons
                .Include(l => l.Module)
                    .ThenInclude(m => m.Course)
                .FirstOrDefaultAsync(l => l.Id == lessonId && l.Module.CourseId == courseId);

            if (lesson == null)
            {
                return null;
            }

            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                return null;
            }

            var isEnrolled = user.EnrolledCourses.Any(c => c.Id == courseId);
            if (!isEnrolled)
            {
                return null;
            }

            var lessonProgress = await _db.LessonProgresses
                .FirstOrDefaultAsync(lp => lp.UserId == user.Id && lp.LessonId == lessonId);

            var nextLesson = await _db.Lessons
                .Where(l => l.Module.CourseId == courseId && l.Id > lessonId)
                .OrderBy(l => l.Id)
                .Select(l => new LessonSummaryViewModel
                {
                    LessonId = l.Id,
                    Title = l.Title,
                    IsCompleted = false
                })
                .FirstOrDefaultAsync();

            return new LessonDetailViewModel
            {
                CourseId = courseId,
                LessonId = lesson.Id,
                CourseTitle = lesson.Module.Course.Title,
                ModuleTitle = lesson.Module.Title,
                Title = lesson.Title,
                VideoUrl = lesson.VideoUrl,
                Content = lesson.Content,
                AttachmentUrl = lesson.AttachmentUrl,
                IsCompleted = lessonProgress?.IsCompleted ?? false,
                NextLesson = nextLesson
            };
        }

        public async Task<bool> MarkLessonCompletedAsync(string firebaseUid, int courseId, int lessonId)
        {
            var lesson = await _db.Lessons
                .Include(l => l.Module)
                    .ThenInclude(m => m.Course)
                .FirstOrDefaultAsync(l => l.Id == lessonId && l.Module.CourseId == courseId);

            if (lesson == null)
            {
                return false;
            }

            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                return false;
            }

            if (!user.EnrolledCourses.Any(c => c.Id == courseId))
            {
                return false;
            }

            var lessonProgress = await _db.LessonProgresses
                .FirstOrDefaultAsync(lp => lp.UserId == user.Id && lp.LessonId == lessonId);

            if (lessonProgress == null)
            {
                lessonProgress = new LessonProgress
                {
                    UserId = user.Id,
                    LessonId = lessonId
                };
                _db.LessonProgresses.Add(lessonProgress);
            }

            lessonProgress.IsCompleted = true;
            lessonProgress.CompletedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            await UpdateModuleProgressAsync(user.Id, lesson.ModuleId);
            await UpdateCourseProgressAsync(user.Id, courseId);

            return true;
        }

        public async Task<bool> EnrollAsync(string firebaseUid, int courseId)
        {
            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                return false;
            }

            var course = await _db.Courses.FindAsync(courseId);
            if (course == null)
            {
                return false;
            }

            if (user.EnrolledCourses.Any(c => c.Id == courseId))
            {
                return true;
            }

            user.EnrolledCourses.Add(course);

            var courseProgress = await _db.CourseProgresses
                .FirstOrDefaultAsync(cp => cp.UserId == user.Id && cp.CourseId == courseId);

            if (courseProgress == null)
            {
                _db.CourseProgresses.Add(new CourseProgress
                {
                    UserId = user.Id,
                    CourseId = courseId,
                    ProgressPercentage = 0,
                    QuizPassed = false,
                    LastUpdated = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<QuizViewModel?> GetQuizAsync(string firebaseUid, int courseId)
        {
            var user = await _db.Users
                .Include(u => u.EnrolledCourses)
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null || !user.EnrolledCourses.Any(c => c.Id == courseId))
            {
                return null;
            }

            var course = await _db.Courses
                .Include(c => c.Quiz)
                    .ThenInclude(q => q.Questions)
                        .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course?.Quiz == null || !course.Quiz.Questions.Any())
            {
                return null;
            }

            return new QuizViewModel
            {
                CourseId = course.Id,
                CourseTitle = course.Title,
                PassingScore = course.Quiz.PassingScore,
                Questions = course.Quiz.Questions
                    .OrderBy(q => q.Id)
                    .Select(q => new QuizQuestionViewModel
                    {
                        QuestionId = q.Id,
                        Text = q.Text,
                        Answers = q.Answers
                            .OrderBy(a => a.Id)
                            .Select(a => new QuizAnswerOptionViewModel
                            {
                                AnswerId = a.Id,
                                Text = a.Text
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        public async Task<QuizResultViewModel?> SubmitQuizAsync(string firebaseUid, int courseId, IDictionary<int, int> answers)
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            if (user == null)
            {
                return null;
            }

            var course = await _db.Courses
                .Include(c => c.Quiz)
                    .ThenInclude(q => q.Questions)
                        .ThenInclude(q => q.Answers)
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course?.Quiz == null || !course.Quiz.Questions.Any())
            {
                return null;
            }

            var quizQuestions = course.Quiz.Questions;
            var totalQuestions = quizQuestions.Count;
            var questionIdSet = quizQuestions.Select(q => q.Id).ToHashSet();
            var normalizedAnswers = answers
                .Where(kvp => questionIdSet.Contains(kvp.Key))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            var correctCount = 0;

            if (normalizedAnswers.Count > 0)
            {
                var correctAnswers = await _db.Answers
                    .Where(a => questionIdSet.Contains(a.QuestionId) && a.IsCorrect)
                    .Select(a => new { a.QuestionId, a.Id })
                    .ToListAsync();

                var correctLookup = correctAnswers
                    .GroupBy(a => a.QuestionId)
                    .ToDictionary(g => g.Key, g => g.Select(a => a.Id).ToHashSet());

                foreach (var kvp in normalizedAnswers)
                {
                    if (correctLookup.TryGetValue(kvp.Key, out var correctIds) && correctIds.Contains(kvp.Value))
                    {
                        correctCount++;
                    }
                }
            }

            var score = totalQuestions == 0 ? 0 : (int)Math.Round((double)correctCount / totalQuestions * 100);
            var passed = score >= course.Quiz.PassingScore;

            _db.QuizAttempts.Add(new QuizAttempt
            {
                UserId = user.Id,
                QuizId = course.Quiz.Id,
                Score = score,
                Passed = passed,
                DateTaken = DateTime.UtcNow
            });

            var courseProgress = await _db.CourseProgresses
                .FirstOrDefaultAsync(cp => cp.UserId == user.Id && cp.CourseId == courseId);

            if (courseProgress == null)
            {
                courseProgress = new CourseProgress
                {
                    UserId = user.Id,
                    CourseId = courseId
                };
                _db.CourseProgresses.Add(courseProgress);
            }

            courseProgress.QuizPassed = passed;
            courseProgress.LastUpdated = DateTime.UtcNow;

            var totalCourseLessons = await _db.Lessons
                .CountAsync(l => l.Module.CourseId == courseId);

            var completedCourseLessons = await _db.LessonProgresses
                .CountAsync(lp => lp.UserId == user.Id && lp.IsCompleted && lp.Lesson.Module.CourseId == courseId);

            var computedProgress = totalCourseLessons == 0
                ? 0
                : (int)Math.Round((double)completedCourseLessons / totalCourseLessons * 100);

            if (passed)
            {
                computedProgress = Math.Max(computedProgress, 100);
            }

            courseProgress.ProgressPercentage = Math.Clamp(computedProgress, 0, 100);

            await _db.SaveChangesAsync();

            string? certificateUrl = null;

            if (passed)
            {
                var certificate = await _certificateService.GenerateCertificateAsync(user.Id, courseId, score);
                certificateUrl = certificate.CertificateUrl;
            }

            return new QuizResultViewModel
            {
                CourseId = courseId,
                CourseTitle = course.Title,
                Score = score,
                Passed = passed,
                PassingScore = course.Quiz.PassingScore,
                CertificateUrl = certificateUrl
            };
        }

        private async Task UpdateModuleProgressAsync(int userId, int moduleId)
        {
            var module = await _db.Modules
                .Include(m => m.Lessons)
                .FirstOrDefaultAsync(m => m.Id == moduleId);

            if (module == null)
            {
                return;
            }

            var totalLessons = module.Lessons.Count;
            var completedLessons = await _db.LessonProgresses
                .CountAsync(lp => lp.UserId == userId && lp.IsCompleted && lp.Lesson.ModuleId == moduleId);

            var moduleProgress = await _db.ModuleProgresses
                .FirstOrDefaultAsync(mp => mp.UserId == userId && mp.ModuleId == moduleId);

            if (moduleProgress == null)
            {
                moduleProgress = new ModuleProgress
                {
                    UserId = userId,
                    ModuleId = moduleId
                };
                _db.ModuleProgresses.Add(moduleProgress);
            }

            moduleProgress.ProgressPercentage = totalLessons == 0
                ? 0
                : (int)Math.Round((double)completedLessons / totalLessons * 100);
            moduleProgress.IsCompleted = totalLessons > 0 && completedLessons >= totalLessons;
            moduleProgress.LastUpdated = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        private async Task UpdateCourseProgressAsync(int userId, int courseId)
        {
            var totalLessons = await _db.Lessons
                .CountAsync(l => l.Module.CourseId == courseId);

            var completedLessons = await _db.LessonProgresses
                .CountAsync(lp => lp.UserId == userId && lp.IsCompleted && lp.Lesson.Module.CourseId == courseId);

            var courseProgress = await _db.CourseProgresses
                .FirstOrDefaultAsync(cp => cp.UserId == userId && cp.CourseId == courseId);

            if (courseProgress == null)
            {
                courseProgress = new CourseProgress
                {
                    UserId = userId,
                    CourseId = courseId
                };
                _db.CourseProgresses.Add(courseProgress);
            }

            courseProgress.ProgressPercentage = totalLessons == 0
                ? 0
                : (int)Math.Round((double)completedLessons / totalLessons * 100);
            courseProgress.ProgressPercentage = Math.Clamp(courseProgress.ProgressPercentage, 0, 100);
            courseProgress.LastUpdated = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }
    }
}
