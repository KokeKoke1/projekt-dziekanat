using ApplicationCore.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

/// Konto uzytkownika systemu dziekanatu (Lab 6).
///
/// Implementuje ISystemUser z rdzenia, dzieki czemu warstwa aplikacji operuje
/// na wlasnym kontrakcie i nie zalezy od ASP.NET Identity.
public class AppUser : IdentityUser, ISystemUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";

    /// Jednostka organizacyjna, np. "Dziekanat", "Wydzial Informatyki".
    public string Department { get; set; } = string.Empty;

    public SystemUserStatus Status { get; set; } = SystemUserStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public DateTime? DeactivatedAt { get; private set; }

    string ISystemUser.Email => Email ?? string.Empty;

    /// Aktywuje konto. Przejscie jest dozwolone tylko ze stanu nieaktywnego
    /// lub oczekujacego - konta zablokowanego nie odblokowuje sie tak po prostu.
    public void Activate()
    {
        if (Status is not (SystemUserStatus.Inactive or SystemUserStatus.PendingActivation))
        {
            throw new InvalidOperationException(
                $"Nie można aktywować konta w stanie {Status}.");
        }

        Status = SystemUserStatus.Active;
        DeactivatedAt = null;
    }

    public void Deactivate(DateTime? now = null)
    {
        if (Status != SystemUserStatus.Active)
        {
            throw new InvalidOperationException(
                $"Nie można dezaktywować konta w stanie {Status}.");
        }

        Status = SystemUserStatus.Inactive;
        DeactivatedAt = now ?? DateTime.UtcNow;
    }

    public void Lock() => Status = SystemUserStatus.Locked;

    public void RegisterLogin(DateTime? now = null) => LastLoginAt = now ?? DateTime.UtcNow;
}

/// Rola z opisem - sam IdentityRole nie pozwala wyjasnic, do czego rola sluzy.
public class AppRole : IdentityRole
{
    public string? Description { get; set; }

    public AppRole() { }

    public AppRole(string roleName, string? description = null) : base(roleName)
        => Description = description;
}
