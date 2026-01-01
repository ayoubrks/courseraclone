using FakeCoursera.Data;
using FakeCoursera.Models;
using FakeCoursera.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

namespace FakeCoursera.Controllers
{
    [Authorize]
    public class AdminDashboardCoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminDashboardCoursesController> _logger;

        public AdminDashboardCoursesController(ApplicationDbContext context, ILogger<AdminDashboardCoursesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> ShowCreateCourse()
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

                var viewModel = new CourseCreationViewModel();
                EnsureMinimumStructure(viewModel);

                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error showing create course page");
                TempData["Error"] = "Unable to load create course page.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditCourse(int id)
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

                var course = await _context.Courses
                    .Include(c => c.Modules)
                        .ThenInclude(m => m.Lessons)
                    .Include(c => c.Quiz)
                        .ThenInclude(q => q.Questions)
                            .ThenInclude(q => q.Answers)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (course == null)
                {
                    TempData["Error"] = "Course not found.";
                    return RedirectToAction("Courses", "AdminDashboard");
                }

                ViewBag.CurrentUser = currentUser;

                var viewModel = new CourseCreationViewModel
                {
                    Id = course.Id,
                    Title = course.Title,
                    Description = course.Description,
                    Category = course.Category,
                    Level = course.Level,
                    Modules = course.Modules
                        .OrderBy(m => m.Id)
                        .Select(m => new ModuleViewModel
                        {
                            Id = m.Id,
                            Title = m.Title,
                            Lessons = m.Lessons
                                .OrderBy(l => l.Id)
                                .Select(l => new LessonViewModel
                                {
                                    Id = l.Id,
                                    Title = l.Title,
                                    VideoUrl = l.VideoUrl,
                                    Content = l.Content,
                                    AttachmentUrl = l.AttachmentUrl
                                })
                                .ToList()
                        })
                        .ToList(),
                    Quiz = course.Quiz == null
                        ? new AdminQuizViewModel()
                        : new AdminQuizViewModel
                        {
                            Id = course.Quiz.Id,
                            Title = course.Quiz.Title,
                            PassingScore = course.Quiz.PassingScore,
                            Questions = course.Quiz.Questions
                                .OrderBy(q => q.Id)
                                .Select(q => new AdminQuestionViewModel
                                {
                                    Id = q.Id,
                                    Text = q.Text,
                                    Answers = q.Answers
                                        .OrderBy(a => a.Id)
                                        .Select(a => new AdminAnswerViewModel
                                        {
                                            Id = a.Id,
                                            Text = a.Text,
                                            IsCorrect = a.IsCorrect
                                        })
                                        .ToList()
                                })
                                .ToList()
                        }
                };

                EnsureMinimumStructure(viewModel);

                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course for editing");
                TempData["Error"] = "Unable to load the course for editing.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(CourseCreationViewModel viewModel)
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
            EnsureMinimumStructure(viewModel);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fix the validation errors before submitting.";
                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var course = new Course
                {
                    Title = viewModel.Title.Trim(),
                    Description = viewModel.Description.Trim(),
                    Category = viewModel.Category.Trim(),
                    Level = viewModel.Level.Trim()
                };

                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                foreach (var moduleVm in viewModel.Modules
                    .Where(m => !string.IsNullOrWhiteSpace(m.Title) || (m.Lessons?.Any(l => HasLessonContent(l)) ?? false)))
                {
                    var module = new Module
                    {
                        Title = moduleVm.Title?.Trim() ?? string.Empty,
                        CourseId = course.Id
                    };
                    _context.Modules.Add(module);
                    await _context.SaveChangesAsync();

                    foreach (var lessonVm in moduleVm.Lessons
                        .Where(l => HasLessonContent(l)))
                    {
                        var lesson = new Lesson
                        {
                            Title = lessonVm.Title?.Trim() ?? string.Empty,
                            VideoUrl = string.IsNullOrWhiteSpace(lessonVm.VideoUrl) ? null : lessonVm.VideoUrl.Trim(),
                            Content = string.IsNullOrWhiteSpace(lessonVm.Content) ? null : lessonVm.Content.Trim(),
                            AttachmentUrl = string.IsNullOrWhiteSpace(lessonVm.AttachmentUrl) ? null : lessonVm.AttachmentUrl.Trim(),
                            ModuleId = module.Id
                        };
                        _context.Lessons.Add(lesson);
                    }
                }

                if (HasQuizContent(viewModel.Quiz))
                {
                    var quiz = new Quiz
                    {
                        Title = string.IsNullOrWhiteSpace(viewModel.Quiz.Title)
                            ? "New Quiz"
                            : viewModel.Quiz.Title.Trim(),
                        PassingScore = viewModel.Quiz.PassingScore ?? 0
                    };
                    _context.Quizzes.Add(quiz);
                    await _context.SaveChangesAsync();

                    foreach (var questionVm in viewModel.Quiz.Questions
                        .Where(q => !string.IsNullOrWhiteSpace(q.Text) || (q.Answers?.Any(a => !string.IsNullOrWhiteSpace(a.Text)) ?? false)))
                    {
                        var question = new Question
                        {
                            Text = questionVm.Text?.Trim() ?? string.Empty,
                            QuizId = quiz.Id
                        };
                        _context.Questions.Add(question);
                        await _context.SaveChangesAsync();

                        foreach (var answerVm in questionVm.Answers
                            .Where(a => !string.IsNullOrWhiteSpace(a.Text)))
                        {
                            var answer = new Answer
                            {
                                Text = answerVm.Text.Trim(),
                                IsCorrect = answerVm.IsCorrect,
                                QuestionId = question.Id
                            };
                            _context.Answers.Add(answer);
                        }
                    }

                    course.QuizId = quiz.Id;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Course created successfully.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course");
                await transaction.RollbackAsync();
                TempData["Error"] = "An error occurred while creating the course.";
                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(CourseCreationViewModel viewModel)
        {
            if (!viewModel.Id.HasValue)
            {
                TempData["Error"] = "Invalid course selection.";
                return RedirectToAction("Courses", "AdminDashboard");
            }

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
            EnsureMinimumStructure(viewModel);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fix the validation errors before submitting.";
                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var course = await _context.Courses
                    .Include(c => c.Modules)
                        .ThenInclude(m => m.Lessons)
                    .Include(c => c.Quiz)
                        .ThenInclude(q => q.Questions)
                            .ThenInclude(q => q.Answers)
                    .FirstOrDefaultAsync(c => c.Id == viewModel.Id.Value);

                if (course == null)
                {
                    TempData["Error"] = "Course not found.";
                    return RedirectToAction("Courses", "AdminDashboard");
                }

                course.Title = viewModel.Title.Trim();
                course.Description = viewModel.Description.Trim();
                course.Category = viewModel.Category.Trim();
                course.Level = viewModel.Level.Trim();

                if (course.Modules.Any())
                {
                    foreach (var module in course.Modules)
                    {
                        if (module.Lessons.Any())
                        {
                            _context.Lessons.RemoveRange(module.Lessons);
                        }
                    }

                    _context.Modules.RemoveRange(course.Modules);
                }

                if (course.Quiz != null)
                {
                    foreach (var question in course.Quiz.Questions)
                    {
                        if (question.Answers.Any())
                        {
                            _context.Answers.RemoveRange(question.Answers);
                        }
                    }

                    _context.Questions.RemoveRange(course.Quiz.Questions);
                    _context.Quizzes.Remove(course.Quiz);
                    course.QuizId = null;
                }

                await _context.SaveChangesAsync();

                foreach (var moduleVm in viewModel.Modules
                    .Where(m => !string.IsNullOrWhiteSpace(m.Title) || (m.Lessons?.Any(l => HasLessonContent(l)) ?? false)))
                {
                    var module = new Module
                    {
                        Title = moduleVm.Title?.Trim() ?? string.Empty,
                        CourseId = course.Id
                    };
                    _context.Modules.Add(module);
                    await _context.SaveChangesAsync();

                    foreach (var lessonVm in moduleVm.Lessons
                        .Where(l => HasLessonContent(l)))
                    {
                        var lesson = new Lesson
                        {
                            Title = lessonVm.Title?.Trim() ?? string.Empty,
                            VideoUrl = string.IsNullOrWhiteSpace(lessonVm.VideoUrl) ? null : lessonVm.VideoUrl.Trim(),
                            Content = string.IsNullOrWhiteSpace(lessonVm.Content) ? null : lessonVm.Content.Trim(),
                            AttachmentUrl = string.IsNullOrWhiteSpace(lessonVm.AttachmentUrl) ? null : lessonVm.AttachmentUrl.Trim(),
                            ModuleId = module.Id
                        };
                        _context.Lessons.Add(lesson);
                    }
                }

                if (HasQuizContent(viewModel.Quiz))
                {
                    var quiz = new Quiz
                    {
                        Title = string.IsNullOrWhiteSpace(viewModel.Quiz.Title)
                            ? "New Quiz"
                            : viewModel.Quiz.Title.Trim(),
                        PassingScore = viewModel.Quiz.PassingScore ?? 0
                    };
                    _context.Quizzes.Add(quiz);
                    await _context.SaveChangesAsync();

                    foreach (var questionVm in viewModel.Quiz.Questions
                        .Where(q => !string.IsNullOrWhiteSpace(q.Text) || (q.Answers?.Any(a => !string.IsNullOrWhiteSpace(a.Text)) ?? false)))
                    {
                        var question = new Question
                        {
                            Text = questionVm.Text?.Trim() ?? string.Empty,
                            QuizId = quiz.Id
                        };
                        _context.Questions.Add(question);
                        await _context.SaveChangesAsync();

                        foreach (var answerVm in questionVm.Answers
                            .Where(a => !string.IsNullOrWhiteSpace(a.Text)))
                        {
                            var answer = new Answer
                            {
                                Text = answerVm.Text.Trim(),
                                IsCorrect = answerVm.IsCorrect,
                                QuestionId = question.Id
                            };
                            _context.Answers.Add(answer);
                        }
                    }

                    course.QuizId = quiz.Id;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Course updated successfully.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course");
                await transaction.RollbackAsync();
                TempData["Error"] = "An error occurred while updating the course.";
                return View("../AdminDashboard/Courses/CreateCourse", viewModel);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourse(int id)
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

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var course = await _context.Courses
                    .Include(c => c.Modules)
                        .ThenInclude(m => m.Lessons)
                    .Include(c => c.Quiz)
                        .ThenInclude(q => q.Questions)
                            .ThenInclude(q => q.Answers)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (course == null)
                {
                    TempData["Error"] = "Course not found.";
                    return RedirectToAction("Courses", "AdminDashboard");
                }

                if (course.Modules.Any())
                {
                    foreach (var module in course.Modules)
                    {
                        if (module.Lessons.Any())
                        {
                            _context.Lessons.RemoveRange(module.Lessons);
                        }
                    }

                    _context.Modules.RemoveRange(course.Modules);
                }

                if (course.Quiz != null)
                {
                    foreach (var question in course.Quiz.Questions)
                    {
                        if (question.Answers.Any())
                        {
                            _context.Answers.RemoveRange(question.Answers);
                        }
                    }

                    _context.Questions.RemoveRange(course.Quiz.Questions);
                    _context.Quizzes.Remove(course.Quiz);
                }

                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Course deleted successfully.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting course");
                await transaction.RollbackAsync();
                TempData["Error"] = "An error occurred while deleting the course.";
                return RedirectToAction("Courses", "AdminDashboard");
            }
        }

        private static void EnsureMinimumStructure(CourseCreationViewModel viewModel)
        {
            viewModel.Modules ??= new List<ModuleViewModel>();
            if (!viewModel.Modules.Any())
            {
                viewModel.Modules.Add(new ModuleViewModel
                {
                    Lessons = new List<LessonViewModel> { new LessonViewModel() }
                });
            }

            foreach (var module in viewModel.Modules)
            {
                module.Lessons ??= new List<LessonViewModel>();
                if (!module.Lessons.Any())
                {
                    module.Lessons.Add(new LessonViewModel());
                }
            }

            viewModel.Quiz ??= new AdminQuizViewModel();
            viewModel.Quiz.Questions ??= new List<AdminQuestionViewModel>();
            if (!viewModel.Quiz.Questions.Any())
            {
                viewModel.Quiz.Questions.Add(new AdminQuestionViewModel
                {
                    Answers = new List<AdminAnswerViewModel>
                    {
                        new AdminAnswerViewModel(),
                        new AdminAnswerViewModel()
                    }
                });
            }

            foreach (var question in viewModel.Quiz.Questions)
            {
                question.Answers ??= new List<AdminAnswerViewModel>();
                if (!question.Answers.Any())
                {
                    question.Answers.Add(new AdminAnswerViewModel());
                    question.Answers.Add(new AdminAnswerViewModel());
                }
            }
        }

        private static bool HasLessonContent(LessonViewModel lesson)
        {
            if (lesson == null)
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(lesson.Title)
                || !string.IsNullOrWhiteSpace(lesson.VideoUrl)
                || !string.IsNullOrWhiteSpace(lesson.Content)
                || !string.IsNullOrWhiteSpace(lesson.AttachmentUrl);
        }

        private static bool HasQuizContent(AdminQuizViewModel quiz)
        {
            if (quiz == null)
            {
                return false;
            }

            var hasQuestions = quiz.Questions?.Any(q => !string.IsNullOrWhiteSpace(q.Text)
                || (q.Answers?.Any(a => !string.IsNullOrWhiteSpace(a.Text)) ?? false)) ?? false;

            return !string.IsNullOrWhiteSpace(quiz.Title)
                || quiz.PassingScore.HasValue
                || hasQuestions;
        }
    }
}
