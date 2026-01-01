namespace FakeCoursera.Models
{
    public class CourseProgress
    {
        public int Id { get; set; }
        public int ProgressPercentage { get; set; }
        public bool QuizPassed { get; set; }
        public DateTime LastUpdated { get; set; }

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int CourseId { get; set; }
        public virtual Course Course { get; set; } = null!;
    }
}