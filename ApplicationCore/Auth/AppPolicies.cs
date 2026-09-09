namespace ApplicationCore.Auth;

/// Nazwy rol i polityk autoryzacji uzywanych w aplikacji (Lab 7).
///
/// Swiadomie sa to stale znakowe, a nie enum: atrybut [Authorize(Policy = ...)]
/// przyjmuje wylacznie wyrazenie stale, wiec enuma i tak trzeba by zamieniac
/// na string w kazdym uzyciu.
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Pracownik";
    public const string User = "User";

    public static readonly string[] All = [Admin, Staff, User];
}

public static class AppPolicies
{
    /// Operacje zastrzezone dla administratora.
    public const string AdminOnly = "AdminOnly";

    /// Modyfikacja danych slownikowych dziekanatu (wykladowcy, przedmioty,
    /// lata akademickie, kierunki) - pracownik dziekanatu albo administrator.
    public const string StaffOrAdmin = "StaffOrAdmin";

    /// Konto musi byc aktywne - dezaktywowane albo zablokowane nie przechodzi,
    /// nawet gdy ma jeszcze wazny token.
    public const string ActiveUser = "ActiveUser";
}
