namespace ApplicationCore.Models.University;

public class Grade : EntityBase
{
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public Guid LecturerId { get; set; }
    public Guid AcademicYearId { get; set; }

    public GradeValue Value { get; set; }
    public GradeType Type { get; set; }
    public DateOnly IssueDate { get; set; }
    public string? CreatedByUserId { get; set; }
}
