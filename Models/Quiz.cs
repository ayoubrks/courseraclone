using System.Collections.Generic;

namespace FakeCoursera.Models
{
    public class Quiz
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int PassingScore { get; set; }

        public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
    }
}