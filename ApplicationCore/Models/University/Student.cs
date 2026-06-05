namespace ApplicationCore.Models.University;

public class Student : Person
{
    public int YearOfStudy { get; set; }
    public string ProgramCode { get; set; } = string.Empty;
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public Guid DegreeProgramId { get; set; }

    public List<Grade> Grades { get; set; } = new();
    public string? CreatedByUserId { get; set; }
}
