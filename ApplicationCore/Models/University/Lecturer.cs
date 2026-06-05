namespace ApplicationCore.Models.University;

public class Lecturer : Person
{
    public string Title { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
}
