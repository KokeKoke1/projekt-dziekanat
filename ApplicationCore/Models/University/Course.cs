namespace ApplicationCore.Models.University;

public class Course : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Ects { get; set; }

    public Semester Semester { get; set; } = Semester.Winter;
    public CompletionType CompletionType { get; set; } = CompletionType.Exam;
}
