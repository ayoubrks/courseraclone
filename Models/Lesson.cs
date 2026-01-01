namespace FakeCoursera.Models
{
    public class Lesson
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? Content { get; set; }
        public string? AttachmentUrl { get; set; }

        public int ModuleId { get; set; }
        public virtual Module Module { get; set; } = null!;
    }
}