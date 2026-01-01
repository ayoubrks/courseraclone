namespace FakeCoursera.Models
{
    public class LessonProgress
    {
        public int Id { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int LessonId { get; set; }
        public virtual Lesson Lesson { get; set; } = null!;
    }
}