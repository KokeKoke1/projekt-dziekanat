using ApplicationCore.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BackendLab01.Hubs;

/// Hub powiadomien o ocenach.
///
/// Klient laczy sie na /hubs/grades i odbiera zdarzenie "GradeIssued" za kazdym
/// razem, gdy ktos wystawi ocene. Dodatkowo moze dolaczyc do grupy konkretnego
/// studenta, zeby dostawac wylacznie jego oceny.
[AllowAnonymous]
public class GradesHub : Hub
{
    public const string GradeIssued = "GradeIssued";

    /// Nazwa grupy SignalR dla powiadomien o jednym studencie.
    public static string StudentGroup(Guid studentId) => $"student-{studentId}";

    public Task SubscribeToStudent(Guid studentId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, StudentGroup(studentId));

    public Task UnsubscribeFromStudent(Guid studentId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, StudentGroup(studentId));
}
