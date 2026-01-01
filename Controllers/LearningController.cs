using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FakeCoursera.Models.ViewModels;
using FakeCoursera.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FakeCoursera.Controllers
{
    [Authorize]
    public class LearningController : Controller
    {
        private readonly ICourseService _courseService;

        public LearningController(ICourseService courseService)
        {
            _courseService = courseService;
        }

        [HttpGet]
        public async Task<IActionResult> Courses()
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = await _courseService.GetUserCoursesIndexAsync(firebaseUid);
            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = viewModel.Username,
                ActiveTab = "courses",
                HasCertificates = viewModel.Courses.Any(c => !string.IsNullOrEmpty(c.CertificateUrl))
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            await _courseService.EnrollAsync(firebaseUid, courseId);
            return RedirectToAction("Course", new { courseId });
        }

        [HttpGet]
        public async Task<IActionResult> Course(int courseId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var course = await _courseService.GetCourseDetailAsync(firebaseUid, courseId);
            if (course == null)
            {
                TempData["Error"] = "Course not found or you are not enrolled.";
                return RedirectToAction("Courses");
            }

            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = User.Identity?.Name ?? course.Title,
                ActiveTab = "courses",
                HasCertificates = !string.IsNullOrEmpty(course.CertificateUrl)
            };

            return View(course);
        }

        [HttpGet]
        public async Task<IActionResult> Lesson(int courseId, int lessonId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var lesson = await _courseService.GetLessonAsync(firebaseUid, courseId, lessonId);
            if (lesson == null)
            {
                TempData["Error"] = "Lesson unavailable. Enroll in the course to continue.";
                return RedirectToAction("Course", new { courseId });
            }

            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = User.Identity?.Name ?? lesson.CourseTitle,
                ActiveTab = "courses",
                HasCertificates = false
            };

            return View(lesson);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteLesson(int courseId, int lessonId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            await _courseService.MarkLessonCompletedAsync(firebaseUid, courseId, lessonId);
            return RedirectToAction("Lesson", new { courseId, lessonId });
        }

        [HttpGet]
        public async Task<IActionResult> Quiz(int courseId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var quiz = await _courseService.GetQuizAsync(firebaseUid, courseId);
            if (quiz == null)
            {
                TempData["Error"] = "Quiz not available yet. Complete course content first.";
                return RedirectToAction("Course", new { courseId });
            }

            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = User.Identity?.Name ?? quiz.CourseTitle,
                ActiveTab = "courses",
                HasCertificates = false
            };

            return View(quiz);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitQuiz(int courseId)
        {
            var firebaseUid = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (firebaseUid == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var answers = new Dictionary<int, int>();
            const string prefix = "answers[";

            System.Console.WriteLine($"SubmitQuiz received keys: {string.Join(", ", Request.Form.Keys)}");

            foreach (var key in Request.Form.Keys)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var closingBracketIndex = key.IndexOf(']', prefix.Length);
                if (closingBracketIndex == -1)
                {
                    continue;
                }

                var keySpan = key.AsSpan(prefix.Length, closingBracketIndex - prefix.Length);
                if (!int.TryParse(keySpan, out var questionId))
                {
                    continue;
                }

                var values = Request.Form[key];
                if (values.Count == 0)
                {
                    continue;
                }

                foreach (var entry in values)
                {
                    if (!int.TryParse(entry, out var answerId))
                    {
                        continue;
                    }

                    answers[questionId] = answerId;
                    break;
                }
            }

            System.Console.WriteLine($"Parsed quiz answers: {string.Join(", ", answers.Select(kvp => $"Q{kvp.Key}=A{kvp.Value}"))}");

            var result = await _courseService.SubmitQuizAsync(firebaseUid, courseId, answers);
            if (result == null)
            {
                TempData["Error"] = "Unable to submit quiz.";
                return RedirectToAction("Quiz", new { courseId });
            }

            ViewBag.UserNav = new UserNavbarViewModel
            {
                Username = User.Identity?.Name ?? result.CourseTitle,
                ActiveTab = "courses",
                HasCertificates = result.Passed && !string.IsNullOrEmpty(result.CertificateUrl)
            };

            return View("QuizResult", result);
        }
    }
}
