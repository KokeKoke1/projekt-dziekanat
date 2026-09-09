using ApplicationCore.Models.University;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF;

public class UniversityDbContext : IdentityDbContext<AppUser, AppRole, string>
{
    public UniversityDbContext(DbContextOptions<UniversityDbContext> options) : base(options) { }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Lecturer> Lecturers => Set<Lecturer>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<DegreeProgram> DegreePrograms => Set<DegreeProgram>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Student>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();

            e.HasMany(s => s.Grades)
                .WithOne(g => g.Student)
                .HasForeignKey(g => g.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(s => s.DegreeProgram)
                .WithMany()
                .HasForeignKey(s => s.DegreeProgramId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Lecturer>().HasKey(l => l.Id);
        builder.Entity<Lecturer>().Property(l => l.Id).ValueGeneratedNever();

        builder.Entity<Course>().HasKey(c => c.Id);
        builder.Entity<Course>().Property(c => c.Id).ValueGeneratedNever();

        builder.Entity<Grade>(e =>
        {
            e.HasKey(g => g.Id);
            e.Property(g => g.Id).ValueGeneratedNever();

            // Restrict: nie kasujemy ocen tylko dlatego, ze ktos usuwa przedmiot
            // albo wykladowce - ocena jest dokumentem, ktory ma przetrwac.
            e.HasOne(g => g.Course)
                .WithMany()
                .HasForeignKey(g => g.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(g => g.Lecturer)
                .WithMany()
                .HasForeignKey(g => g.LecturerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(g => g.AcademicYear)
                .WithMany()
                .HasForeignKey(g => g.AcademicYearId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AcademicYear>().HasKey(a => a.Id);
        builder.Entity<AcademicYear>().Property(a => a.Id).ValueGeneratedNever();

        builder.Entity<DegreeProgram>().HasKey(d => d.Id);
        builder.Entity<DegreeProgram>().Property(d => d.Id).ValueGeneratedNever();
    }
}
