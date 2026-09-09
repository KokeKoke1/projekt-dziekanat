using ApplicationCore.Auth;
using ApplicationCore.Interfaces.Identity;
using ApplicationCore.Models.Identity;
using ApplicationCore.Models.University;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF;

public class UniversitySeeder : IDataSeeder
{
    private readonly UniversityDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<AppRole> _roleManager;

    public UniversitySeeder(UniversityDbContext db, UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (_db.Database.IsRelational())
            await _db.Database.MigrateAsync(cancellationToken);
        else
            await _db.Database.EnsureCreatedAsync(cancellationToken);

        await SeedRolesAsync();
        await SeedUsersAsync();
        await SeedDataAsync();
    }

    private async Task SeedRolesAsync()
    {
        var descriptions = new Dictionary<string, string>
        {
            [AppRoles.Admin] = "Pełne uprawnienia, w tym usuwanie danych słownikowych.",
            [AppRoles.Staff] = "Pracownik dziekanatu - prowadzi dane słownikowe uczelni.",
            [AppRoles.User]  = "Konto podstawowe nadawane przy rejestracji."
        };

        foreach (var role in AppRoles.All)
        {
            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new AppRole(role, descriptions.GetValueOrDefault(role)));
        }
    }

    private async Task SeedUsersAsync()
    {
        if (await _userManager.FindByEmailAsync("admin@wsei.edu.pl") == null)
        {
            var admin = new AppUser
            {
                UserName = "admin@wsei.edu.pl", Email = "admin@wsei.edu.pl",
                FirstName = "Admin", LastName = "WSEI",
                Department = "Rektorat", Status = SystemUserStatus.Active,
                EmailConfirmed = true
            };
            await _userManager.CreateAsync(admin, "Admin@123!");
            await _userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }

        if (await _userManager.FindByEmailAsync("dziekanat@wsei.edu.pl") == null)
        {
            var pracownik = new AppUser
            {
                UserName = "dziekanat@wsei.edu.pl", Email = "dziekanat@wsei.edu.pl",
                FirstName = "Pracownik", LastName = "Dziekanatu",
                Department = "Dziekanat", Status = SystemUserStatus.Active,
                EmailConfirmed = true
            };
            await _userManager.CreateAsync(pracownik, "Dziekanat@123!");
            await _userManager.AddToRoleAsync(pracownik, AppRoles.Staff);
        }
    }

    private async Task SeedDataAsync()
    {
        if (await _db.AcademicYears.AnyAsync()) return;

        var year2324 = new AcademicYear { Name = "2023/2024", StartYear = 2023, EndYear = 2024 };
        var year2425 = new AcademicYear { Name = "2024/2025", StartYear = 2024, EndYear = 2025 };
        _db.AcademicYears.AddRange(year2324, year2425);

        var inf = new DegreeProgram { Name = "Informatyka", Code = "INF" };
        var zif = new DegreeProgram { Name = "Zarządzanie i Informatyka", Code = "ZIF" };
        var eit = new DegreeProgram { Name = "Elektronika i Telekomunikacja", Code = "EIT" };
        _db.DegreePrograms.AddRange(inf, zif, eit);

        var po  = new Course { Name = "Programowanie obiektowe",      Code = "INF101", Ects = 6 };
        var bd  = new Course { Name = "Bazy danych",                  Code = "INF201", Ects = 5 };
        var md  = new Course { Name = "Matematyka dyskretna",         Code = "MAT101", Ects = 4 };
        var si  = new Course { Name = "Sieci komputerowe",            Code = "INF301", Ects = 5 };
        var web = new Course { Name = "Technologie webowe",           Code = "INF401", Ects = 4 };
        var alg = new Course { Name = "Algorytmy i struktury danych", Code = "INF102", Ects = 6 };
        _db.Courses.AddRange(po, bd, md, si, web, alg);

        var adminUser = await _userManager.FindByEmailAsync("admin@wsei.edu.pl");
        var adminId = adminUser?.Id;

        var kowalski = new Lecturer { FirstName = "Jan",    LastName = "Kowalski",   Email = "j.kowalski@wsei.edu.pl", Pesel = "65030112345", Title = "dr hab.",       Faculty = "Informatyki" };
        var nowak    = new Lecturer { FirstName = "Anna",   LastName = "Nowak",      Email = "a.nowak@wsei.edu.pl",    Pesel = "72051023456", Title = "prof. dr hab.", Faculty = "Informatyki" };
        var witek    = new Lecturer { FirstName = "Tomasz", LastName = "Witkowski",  Email = "t.witkowski@wsei.edu.pl",Pesel = "80112034567", Title = "mgr",           Faculty = "Matematyki" };
        _db.Lecturers.AddRange(kowalski, nowak, witek);

        var s1 = new Student { FirstName = "Marek",     LastName = "Wiśniewski",  Email = "m.wisniewski@student.wsei.edu.pl",  Pesel = "03010134567", ProgramCode = "INF", YearOfStudy = 3, DegreeProgramId = inf.Id, Status = StudentStatus.Active,   CreatedByUserId = adminId };
        var s2 = new Student { FirstName = "Karolina",  LastName = "Zając",       Email = "k.zajac@student.wsei.edu.pl",       Pesel = "04020245678", ProgramCode = "INF", YearOfStudy = 2, DegreeProgramId = inf.Id, Status = StudentStatus.Active,   CreatedByUserId = adminId };
        var s3 = new Student { FirstName = "Piotr",     LastName = "Lewandowski", Email = "p.lewandowski@student.wsei.edu.pl", Pesel = "02030356789", ProgramCode = "ZIF", YearOfStudy = 1, DegreeProgramId = zif.Id, Status = StudentStatus.Active,   CreatedByUserId = adminId };
        var s4 = new Student { FirstName = "Natalia",   LastName = "Kowalczyk",   Email = "n.kowalczyk@student.wsei.edu.pl",   Pesel = "05040467890", ProgramCode = "INF", YearOfStudy = 2, DegreeProgramId = inf.Id, Status = StudentStatus.Active,   CreatedByUserId = adminId };
        var s5 = new Student { FirstName = "Bartosz",   LastName = "Maj",         Email = "b.maj@student.wsei.edu.pl",         Pesel = "01050578901", ProgramCode = "EIT", YearOfStudy = 1, DegreeProgramId = eit.Id, Status = StudentStatus.Active,   CreatedByUserId = adminId };
        var s6 = new Student { FirstName = "Aleksandra",LastName = "Dąbrowska",   Email = "a.dabrowska@student.wsei.edu.pl",   Pesel = "03060689012", ProgramCode = "ZIF", YearOfStudy = 3, DegreeProgramId = zif.Id, Status = StudentStatus.Graduated, CreatedByUserId = adminId };
        _db.Students.AddRange(s1, s2, s3, s4, s5, s6);

        _db.Grades.AddRange(
            new Grade { StudentId = s1.Id, CourseId = po.Id,  LecturerId = kowalski.Id, AcademicYearId = year2324.Id, Value = GradeValue.Grade45, Type = GradeType.Exam,            IssueDate = new DateOnly(2024, 1, 22), CreatedByUserId = adminId },
            new Grade { StudentId = s1.Id, CourseId = bd.Id,  LecturerId = nowak.Id,    AcademicYearId = year2324.Id, Value = GradeValue.Grade40, Type = GradeType.CreditWithGrade, IssueDate = new DateOnly(2024, 2, 8),  CreatedByUserId = adminId },
            new Grade { StudentId = s1.Id, CourseId = md.Id,  LecturerId = witek.Id,    AcademicYearId = year2324.Id, Value = GradeValue.Grade35, Type = GradeType.Exam,            IssueDate = new DateOnly(2024, 1, 30), CreatedByUserId = adminId },
            new Grade { StudentId = s1.Id, CourseId = alg.Id, LecturerId = kowalski.Id, AcademicYearId = year2425.Id, Value = GradeValue.Grade50, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 20), CreatedByUserId = adminId },
            new Grade { StudentId = s2.Id, CourseId = po.Id,  LecturerId = kowalski.Id, AcademicYearId = year2425.Id, Value = GradeValue.Grade50, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 19), CreatedByUserId = adminId },
            new Grade { StudentId = s2.Id, CourseId = web.Id, LecturerId = nowak.Id,    AcademicYearId = year2425.Id, Value = GradeValue.Grade45, Type = GradeType.CreditWithGrade, IssueDate = new DateOnly(2025, 2, 3),  CreatedByUserId = adminId },
            new Grade { StudentId = s4.Id, CourseId = si.Id,  LecturerId = nowak.Id,    AcademicYearId = year2425.Id, Value = GradeValue.Grade30, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 28), CreatedByUserId = adminId }
        );

        await _db.SaveChangesAsync();
    }
}
