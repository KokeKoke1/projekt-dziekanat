using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Dziekanat.Grpc;
using Grpc.Core;

namespace BackendLab01.Grpc;

/// Implementacja uslugi gRPC dziekanatu (Lab 10).
///
/// Korzysta z tego samego IStudentService co kontrolery REST - gRPC jest tylko
/// druga forma dostepu do tej samej logiki, a nie rownolegla implementacja.
public class StudentsGrpcService : StudentsService.StudentsServiceBase
{
    private readonly IStudentService _students;

    public StudentsGrpcService(IStudentService students) => _students = students;

    public override async Task<StudentReply> GetStudent(StudentRequest request, ServerCallContext context)
    {
        var id = ParseId(request.StudentId);

        var student = await _students.GetByIdAsync(id)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Nie ma studenta o id {id}."));

        return new StudentReply
        {
            Id = student.Id.ToString(),
            FirstName = student.FirstName,
            LastName = student.LastName,
            Email = student.Email,
            ProgramCode = student.ProgramCode,
            YearOfStudy = student.YearOfStudy,
            Status = student.Status.ToString()
        };
    }

    public override async Task<ListStudentsReply> ListStudents(ListStudentsRequest request, ServerCallContext context)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var size = request.Size <= 0 ? 10 : request.Size;

        var paged = await _students.GetPagedAsync(page, size);

        var reply = new ListStudentsReply
        {
            TotalCount = paged.TotalCount,
            Page = paged.Page,
            Size = paged.PageSize
        };

        reply.Students.AddRange(paged.Items.Select(s => new StudentReply
        {
            Id = s.Id.ToString(),
            FirstName = s.FirstName,
            LastName = s.LastName,
            Email = s.Email,
            ProgramCode = s.ProgramCode,
            YearOfStudy = s.YearOfStudy,
            Status = s.Status.ToString()
        }));

        return reply;
    }

    public override async Task<GradesReply> GetGrades(StudentRequest request, ServerCallContext context)
    {
        var id = ParseId(request.StudentId);

        var student = await _students.GetByIdAsync(id)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Nie ma studenta o id {id}."));

        var grades = await _students.GetGradesAsync(id);

        var reply = new GradesReply
        {
            StudentId = student.Id.ToString(),
            StudentName = $"{student.FirstName} {student.LastName}",
            Average = grades.Count == 0 ? 0 : Math.Round(grades.Average(g => (int)g.Value / 10.0), 2)
        };

        reply.Grades.AddRange(grades.Select(g => new GradeReply
        {
            GradeId = g.Id.ToString(),
            CourseName = g.CourseName,
            LecturerName = g.LecturerName,
            AcademicYear = g.AcademicYear,
            Value = (int)g.Value / 10.0,
            ValueName = g.Value.PolishName(),
            Type = g.Type.ToString(),
            IssueDate = g.IssueDate.ToString("yyyy-MM-dd")
        }));

        return reply;
    }

    private static Guid ParseId(string raw) =>
        Guid.TryParse(raw, out var id)
            ? id
            : throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"'{raw}' nie jest poprawnym identyfikatorem GUID."));
}
