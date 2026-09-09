namespace ApplicationCore.Models.Identity;

/// Kontrakt uzytkownika systemu widziany przez rdzen aplikacji (Lab 6).
///
/// Rdzen nie wie nic o ASP.NET Identity - implementacja (AppUser) siedzi
/// w Infrastructure i dopiero ona dziedziczy po IdentityUser.
public interface ISystemUser
{
    string Id { get; }
    string Email { get; }
    string FirstName { get; }
    string LastName { get; }
    string FullName { get; }
    string Department { get; }
    SystemUserStatus Status { get; }
    DateTime CreatedAt { get; }
}

public enum SystemUserStatus
{
    Active,
    Inactive,
    Locked,
    PendingActivation
}
