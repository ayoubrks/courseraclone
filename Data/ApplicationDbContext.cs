using Microsoft.EntityFrameworkCore;
using FakeCoursera.Models;

namespace FakeCoursera.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<Module> Modules => Set<Module>();
        public DbSet<Lesson> Lessons => Set<Lesson>();
        public DbSet<Quiz> Quizzes => Set<Quiz>();
        public DbSet<Question> Questions => Set<Question>();
        public DbSet<Answer> Answers => Set<Answer>();
        public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
        public DbSet<ModuleProgress> ModuleProgresses => Set<ModuleProgress>();
        public DbSet<CourseProgress> CourseProgresses => Set<CourseProgress>();
        public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
        public DbSet<Certificate> Certificates => Set<Certificate>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasDiscriminator<string>("Discriminator")
                .HasValue<User>("User")
                .HasValue<Admin>("Admin");

            modelBuilder.Entity<Course>()
                .HasMany(c => c.EnrolledUsers)
                .WithMany(u => u.EnrolledCourses)
                .UsingEntity<Dictionary<string, object>>(
                    "CourseUser",
                    j => j.HasOne<User>().WithMany().HasForeignKey("UserId"),
                    j => j.HasOne<Course>().WithMany().HasForeignKey("CourseId"));

            base.OnModelCreating(modelBuilder);
        }
    }
}