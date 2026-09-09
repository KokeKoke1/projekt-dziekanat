namespace ApplicationCore.Models.University;

public class DegreeProgram : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;

    public DegreeType DegreeType { get; set; } = DegreeType.Bachelor;

    /// Liczba semestrow trwania kierunku.
    public int DurationSemesters { get; set; } = 6;
}
