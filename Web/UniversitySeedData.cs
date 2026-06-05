using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace BackendLab01;

public static class UniversitySeedData
{
    public static void SeedUniversity(this WebApplication app)
    {
        var uow = app.Services.GetRequiredService<IUniversityUnitOfWork>();

        var year2425 = new AcademicYear { Name = "2024/2025", StartYear = 2024, EndYear = 2025 };
        var year2324 = new AcademicYear { Name = "2023/2024", StartYear = 2023, EndYear = 2024 };
        uow.AcademicYears.Add(year2425);
        uow.AcademicYears.Add(year2324);

        var cs = new Course { Name = "Programowanie obiektowe", Code = "CS101", Ects = 6 };
        var db = new Course { Name = "Bazy danych", Code = "CS201", Ects = 5 };
        var math = new Course { Name = "Matematyka dyskretna", Code = "MAT101", Ects = 4 };
        uow.Courses.Add(cs);
        uow.Courses.Add(db);
        uow.Courses.Add(math);

        var lecturerKowal = new Lecturer
        {
            FirstName = "Jan", LastName = "Kowalski",
            Email = "j.kowalski@wsei.edu.pl",
            Pesel = "70010112345",
            Title = "dr", Faculty = "Informatyki"
        };
        var lecturerNowak = new Lecturer
        {
            FirstName = "Anna", LastName = "Nowak",
            Email = "a.nowak@wsei.edu.pl",
            Pesel = "80020223456",
            Title = "prof.", Faculty = "Informatyki"
        };
        uow.Lecturers.Add(lecturerKowal);
        uow.Lecturers.Add(lecturerNowak);

        var student1 = new Student
        {
            FirstName = "Marek", LastName = "Wiśniewski",
            Email = "m.wisniewski@student.wsei.edu.pl",
            Pesel = "03010134567",
            ProgramCode = "INF", YearOfStudy = 2,
            Status = StudentStatus.Active
        };
        var student2 = new Student
        {
            FirstName = "Karolina", LastName = "Zając",
            Email = "k.zajac@student.wsei.edu.pl",
            Pesel = "04020245678",
            ProgramCode = "INF", YearOfStudy = 1,
            Status = StudentStatus.Active
        };
        var student3 = new Student
        {
            FirstName = "Piotr", LastName = "Lewandowski",
            Email = "p.lewandowski@student.wsei.edu.pl",
            Pesel = "02030356789",
            ProgramCode = "INF", YearOfStudy = 3,
            Status = StudentStatus.Active
        };
        uow.Students.Add(student1);
        uow.Students.Add(student2);
        uow.Students.Add(student3);

        var grade1 = new Grade
        {
            StudentId = student1.Id, CourseId = cs.Id,
            LecturerId = lecturerKowal.Id, AcademicYearId = year2425.Id,
            Value = GradeValue.Grade45, Type = GradeType.Exam,
            IssueDate = new DateOnly(2025, 1, 20)
        };
        var grade2 = new Grade
        {
            StudentId = student1.Id, CourseId = db.Id,
            LecturerId = lecturerNowak.Id, AcademicYearId = year2425.Id,
            Value = GradeValue.Grade40, Type = GradeType.CreditWithGrade,
            IssueDate = new DateOnly(2025, 2, 10)
        };
        uow.Grades.Add(grade1);
        uow.Grades.Add(grade2);
        student1.Grades.Add(grade1);
        student1.Grades.Add(grade2);
        uow.Students.Update(student1.Id, student1);
    }
}
