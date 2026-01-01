using System.Collections.Generic;

namespace FakeCoursera.Models
{
    public class Course
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;

        public int? QuizId { get; set; }
        public virtual Quiz? Quiz { get; set; }

        public virtual ICollection<Module> Modules { get; set; } = new List<Module>();
        public virtual ICollection<User> EnrolledUsers { get; set; } = new List<User>();
    }
}