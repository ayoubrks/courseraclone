using System.Collections.Generic;

namespace FakeCoursera.Models
{
    public class Question
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;

        public int QuizId { get; set; }
        public virtual Quiz Quiz { get; set; } = null!;

        public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();
    }
}