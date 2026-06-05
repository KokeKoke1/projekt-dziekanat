using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace BackendLab01;

public static class UniversitySeedData
{
    public static void SeedUniversity(this WebApplication app)
    {
        var uow = app.Services.GetRequiredService<IUniversityUnitOfWork>();

        // Lata akademickie
        var year2324 = new AcademicYear { Name = "2023/2024", StartYear = 2023, EndYear = 2024 };
        var year2425 = new AcademicYear { Name = "2024/2025", StartYear = 2024, EndYear = 2025 };
        uow.AcademicYears.Add(year2324);
        uow.AcademicYears.Add(year2425);

        // Kierunki
        var inf = new DegreeProgram { Name = "Informatyka", Code = "INF" };
        var zif = new DegreeProgram { Name = "Zarządzanie i Informatyka", Code = "ZIF" };
        var eit = new DegreeProgram { Name = "Elektronika i Telekomunikacja", Code = "EIT" };
        uow.DegreePrograms.Add(inf);
        uow.DegreePrograms.Add(zif);
        uow.DegreePrograms.Add(eit);

        // Przedmioty
        var po  = new Course { Name = "Programowanie obiektowe",       Code = "INF101", Ects = 6 };
        var bd  = new Course { Name = "Bazy danych",                   Code = "INF201", Ects = 5 };
        var md  = new Course { Name = "Matematyka dyskretna",          Code = "MAT101", Ects = 4 };
        var si  = new Course { Name = "Sieci komputerowe",             Code = "INF301", Ects = 5 };
        var web = new Course { Name = "Technologie webowe",            Code = "INF401", Ects = 4 };
        var alg = new Course { Name = "Algorytmy i struktury danych",  Code = "INF102", Ects = 6 };
        uow.Courses.Add(po);
        uow.Courses.Add(bd);
        uow.Courses.Add(md);
        uow.Courses.Add(si);
        uow.Courses.Add(web);
        uow.Courses.Add(alg);

        // Wykładowcy
        var kowalski = new Lecturer
        {
            FirstName = "Jan",    LastName = "Kowalski",
            Email  = "j.kowalski@wsei.edu.pl", Pesel = "65030112345",
            Title  = "dr hab.",   Faculty = "Informatyki"
        };
        var nowak = new Lecturer
        {
            FirstName = "Anna",   LastName = "Nowak",
            Email  = "a.nowak@wsei.edu.pl",    Pesel = "72051023456",
            Title  = "prof. dr hab.", Faculty = "Informatyki"
        };
        var witek = new Lecturer
        {
            FirstName = "Tomasz", LastName = "Witkowski",
            Email  = "t.witkowski@wsei.edu.pl", Pesel = "80112034567",
            Title  = "mgr",       Faculty = "Matematyki"
        };
        uow.Lecturers.Add(kowalski);
        uow.Lecturers.Add(nowak);
        uow.Lecturers.Add(witek);

        // Studenci
        var s1 = new Student
        {
            FirstName = "Marek",    LastName = "Wiśniewski",
            Email = "m.wisniewski@student.wsei.edu.pl", Pesel = "03010134567",
            ProgramCode = "INF",  YearOfStudy = 3, DegreeProgramId = inf.Id,
            Status = StudentStatus.Active
        };
        var s2 = new Student
        {
            FirstName = "Karolina", LastName = "Zając",
            Email = "k.zajac@student.wsei.edu.pl",      Pesel = "04020245678",
            ProgramCode = "INF",  YearOfStudy = 2, DegreeProgramId = inf.Id,
            Status = StudentStatus.Active
        };
        var s3 = new Student
        {
            FirstName = "Piotr",    LastName = "Lewandowski",
            Email = "p.lewandowski@student.wsei.edu.pl", Pesel = "02030356789",
            ProgramCode = "ZIF",  YearOfStudy = 1, DegreeProgramId = zif.Id,
            Status = StudentStatus.Active
        };
        var s4 = new Student
        {
            FirstName = "Natalia",  LastName = "Kowalczyk",
            Email = "n.kowalczyk@student.wsei.edu.pl",  Pesel = "05040467890",
            ProgramCode = "INF",  YearOfStudy = 2, DegreeProgramId = inf.Id,
            Status = StudentStatus.Active
        };
        var s5 = new Student
        {
            FirstName = "Bartosz",  LastName = "Maj",
            Email = "b.maj@student.wsei.edu.pl",        Pesel = "01050578901",
            ProgramCode = "EIT",  YearOfStudy = 1, DegreeProgramId = eit.Id,
            Status = StudentStatus.Active
        };
        var s6 = new Student
        {
            FirstName = "Aleksandra", LastName = "Dąbrowska",
            Email = "a.dabrowska@student.wsei.edu.pl",  Pesel = "03060689012",
            ProgramCode = "ZIF",  YearOfStudy = 3, DegreeProgramId = zif.Id,
            Status = StudentStatus.Graduated
        };
        uow.Students.Add(s1);
        uow.Students.Add(s2);
        uow.Students.Add(s3);
        uow.Students.Add(s4);
        uow.Students.Add(s5);
        uow.Students.Add(s6);

        // Oceny dla s1 (Marek Wiśniewski)
        var g1 = new Grade { StudentId = s1.Id, CourseId = po.Id,  LecturerId = kowalski.Id, AcademicYearId = year2324.Id, Value = GradeValue.Grade45, Type = GradeType.Exam,            IssueDate = new DateOnly(2024, 1, 22) };
        var g2 = new Grade { StudentId = s1.Id, CourseId = bd.Id,  LecturerId = nowak.Id,    AcademicYearId = year2324.Id, Value = GradeValue.Grade40, Type = GradeType.CreditWithGrade, IssueDate = new DateOnly(2024, 2, 8)  };
        var g3 = new Grade { StudentId = s1.Id, CourseId = md.Id,  LecturerId = witek.Id,    AcademicYearId = year2324.Id, Value = GradeValue.Grade35, Type = GradeType.Exam,            IssueDate = new DateOnly(2024, 1, 30) };
        var g4 = new Grade { StudentId = s1.Id, CourseId = alg.Id, LecturerId = kowalski.Id, AcademicYearId = year2425.Id, Value = GradeValue.Grade50, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 20) };

        // Oceny dla s2 (Karolina Zając)
        var g5 = new Grade { StudentId = s2.Id, CourseId = po.Id,  LecturerId = kowalski.Id, AcademicYearId = year2425.Id, Value = GradeValue.Grade50, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 19) };
        var g6 = new Grade { StudentId = s2.Id, CourseId = web.Id, LecturerId = nowak.Id,    AcademicYearId = year2425.Id, Value = GradeValue.Grade45, Type = GradeType.CreditWithGrade, IssueDate = new DateOnly(2025, 2, 3)  };

        // Oceny dla s4 (Natalia Kowalczyk)
        var g7 = new Grade { StudentId = s4.Id, CourseId = si.Id,  LecturerId = nowak.Id,    AcademicYearId = year2425.Id, Value = GradeValue.Grade30, Type = GradeType.Exam,            IssueDate = new DateOnly(2025, 1, 28) };

        foreach (var g in new[] { g1, g2, g3, g4 }) { uow.Grades.Add(g); s1.Grades.Add(g); }
        foreach (var g in new[] { g5, g6 })          { uow.Grades.Add(g); s2.Grades.Add(g); }
        uow.Grades.Add(g7); s4.Grades.Add(g7);

        uow.Students.Update(s1.Id, s1);
        uow.Students.Update(s2.Id, s2);
        uow.Students.Update(s4.Id, s4);
    }
}
