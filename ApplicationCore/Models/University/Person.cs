namespace ApplicationCore.Models.University;

public abstract class Person : EntityBase
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Pesel { get; set; } = string.Empty;

    public string FullName => $"{FirstName} {LastName}";
}
