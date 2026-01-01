namespace FakeCoursera.Models
{
    public class QuizAttempt
    {
        public int Id { get; set; }
        public int Score { get; set; }
        public bool Passed { get; set; }
        public DateTime DateTaken { get; set; }

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int QuizId { get; set; }
        public virtual Quiz Quiz { get; set; } = null!;
    }
}