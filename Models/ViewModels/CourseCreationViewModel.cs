using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FakeCoursera.Models.ViewModels
{
    public class CourseCreationViewModel
    {
        public int? Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Level { get; set; } = string.Empty;

        public List<ModuleViewModel> Modules { get; set; } = new();

        public AdminQuizViewModel Quiz { get; set; } = new();
    }

    public class ModuleViewModel
    {
        public int? Id { get; set; }

        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public List<LessonViewModel> Lessons { get; set; } = new();
    }

    public class LessonViewModel
    {
        public int? Id { get; set; }

        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? VideoUrl { get; set; }

        public string? Content { get; set; }

        [StringLength(500)]
        public string? AttachmentUrl { get; set; }
    }

    public class AdminQuizViewModel
    {
        public int? Id { get; set; }

        [StringLength(200)]
        public string? Title { get; set; }

        [Range(0, 100)]
        public int? PassingScore { get; set; }

        public List<AdminQuestionViewModel> Questions { get; set; } = new();
    }

    public class AdminQuestionViewModel
    {
        public int? Id { get; set; }

        [StringLength(500)]
        public string Text { get; set; } = string.Empty;

        public List<AdminAnswerViewModel> Answers { get; set; } = new();
    }

    public class AdminAnswerViewModel
    {
        public int? Id { get; set; }

        [StringLength(300)]
        public string Text { get; set; } = string.Empty;

        public bool IsCorrect { get; set; }
    }
}
