namespace FakeCoursera.Models
{
    public class ModuleProgress
    {
        public int Id { get; set; }
        public bool IsCompleted { get; set; }
        public int ProgressPercentage { get; set; }
        public DateTime LastUpdated { get; set; }

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int ModuleId { get; set; }
        public virtual Module Module { get; set; } = null!;
    }
}