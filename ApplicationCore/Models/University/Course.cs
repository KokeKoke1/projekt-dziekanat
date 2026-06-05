namespace ApplicationCore.Models.University;

public class Course : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Ects { get; set; }
}
