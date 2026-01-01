namespace FakeCoursera.Models
{
    public class Certificate
    {
        public int Id { get; set; }
        public string CertificateUrl { get; set; } = string.Empty;
        public DateTime IssuedDate { get; set; }

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int CourseId { get; set; }
        public virtual Course Course { get; set; } = null!;
    }
}