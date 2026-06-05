namespace ApplicationCore.Models.University;

public class AcademicYear : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public int StartYear { get; set; }
    public int EndYear { get; set; }

    public override string ToString() => $"{StartYear}/{EndYear}";
}
