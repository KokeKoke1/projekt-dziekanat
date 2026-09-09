using ApplicationCore.Models.Identity;
using Infrastructure.Identity;
using Xunit;

namespace UnitTest.University;

/// Przejscia stanu konta uzytkownika systemu (Lab 6).
///
/// Metody Activate/Deactivate maja pilnowac, ze przejscie jest sensowne -
/// inaczej byloby to zwykle ustawienie pola i nie warto by ich pisac.
public class AppUserTest
{
    private static AppUser NewUser(SystemUserStatus status) => new()
    {
        UserName = "test@wsei.edu.pl",
        Email = "test@wsei.edu.pl",
        FirstName = "Jan",
        LastName = "Testowy",
        Department = "Dziekanat",
        Status = status
    };

    [Fact]
    public void FullName_JoinsFirstAndLastName()
    {
        Assert.Equal("Jan Testowy", NewUser(SystemUserStatus.Active).FullName);
    }

    [Theory]
    [InlineData(SystemUserStatus.Inactive)]
    [InlineData(SystemUserStatus.PendingActivation)]
    public void Activate_FromInactiveOrPending_MakesUserActive(SystemUserStatus initial)
    {
        var user = NewUser(initial);

        user.Activate();

        Assert.Equal(SystemUserStatus.Active, user.Status);
        Assert.Null(user.DeactivatedAt);
    }

    [Theory]
    [InlineData(SystemUserStatus.Active)]
    [InlineData(SystemUserStatus.Locked)]
    public void Activate_FromActiveOrLocked_Throws(SystemUserStatus initial)
    {
        var user = NewUser(initial);

        Assert.Throws<InvalidOperationException>(() => user.Activate());
    }

    [Fact]
    public void Deactivate_FromActive_RecordsTimestamp()
    {
        var user = NewUser(SystemUserStatus.Active);
        var moment = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        user.Deactivate(moment);

        Assert.Equal(SystemUserStatus.Inactive, user.Status);
        Assert.Equal(moment, user.DeactivatedAt);
    }

    [Fact]
    public void Deactivate_FromInactive_Throws()
    {
        var user = NewUser(SystemUserStatus.Inactive);

        Assert.Throws<InvalidOperationException>(() => user.Deactivate());
    }

    [Fact]
    public void ActivateAfterDeactivate_ClearsDeactivationTimestamp()
    {
        var user = NewUser(SystemUserStatus.Active);

        user.Deactivate();
        user.Activate();

        Assert.Equal(SystemUserStatus.Active, user.Status);
        Assert.Null(user.DeactivatedAt);
    }

    [Fact]
    public void RegisterLogin_StoresLastLoginTime()
    {
        var user = NewUser(SystemUserStatus.Active);
        var moment = new DateTime(2026, 6, 1, 8, 30, 0, DateTimeKind.Utc);

        user.RegisterLogin(moment);

        Assert.Equal(moment, user.LastLoginAt);
    }
}
