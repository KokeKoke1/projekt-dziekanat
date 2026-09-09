namespace ApplicationCore.Models.University;

public class Student : Person
{
    public int YearOfStudy { get; set; }
    public string ProgramCode { get; set; } = string.Empty;
    public StudentStatus Status { get; set; } = StudentStatus.Active;

    // Opcjonalny, bo studenci zakladani przez API podaja tylko ProgramCode.
    // Serwis dowiazuje kierunek po kodzie, jesli taki istnieje.
    public Guid? DegreeProgramId { get; set; }
    public DegreeProgram? DegreeProgram { get; set; }

    public List<Grade> Grades { get; set; } = new();
    public string? CreatedByUserId { get; set; }
}
