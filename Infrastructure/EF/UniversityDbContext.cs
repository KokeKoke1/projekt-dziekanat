using ApplicationCore.Models.University;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF;

public class UniversityDbContext : IdentityDbContext<ApplicationUser>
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

        builder.Entity<Student>().HasKey(s => s.Id);
        builder.Entity<Student>().Property(s => s.Id).ValueGeneratedNever();
        builder.Entity<Student>().Ignore(s => s.Grades);

        builder.Entity<Lecturer>().HasKey(l => l.Id);
        builder.Entity<Lecturer>().Property(l => l.Id).ValueGeneratedNever();

        builder.Entity<Course>().HasKey(c => c.Id);
        builder.Entity<Course>().Property(c => c.Id).ValueGeneratedNever();

        builder.Entity<Grade>().HasKey(g => g.Id);
        builder.Entity<Grade>().Property(g => g.Id).ValueGeneratedNever();

        builder.Entity<AcademicYear>().HasKey(a => a.Id);
        builder.Entity<AcademicYear>().Property(a => a.Id).ValueGeneratedNever();

        builder.Entity<DegreeProgram>().HasKey(d => d.Id);
        builder.Entity<DegreeProgram>().Property(d => d.Id).ValueGeneratedNever();
    }
}
