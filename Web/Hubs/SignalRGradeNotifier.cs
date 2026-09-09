using ApplicationCore.Events;
using ApplicationCore.Interfaces.Messaging;
using Microsoft.AspNetCore.SignalR;

namespace BackendLab01.Hubs;

/// Rozsyla zdarzenie o wystawionej ocenie przez SignalR:
/// wszystkim podlaczonym oraz - osobno - subskrybentom danego studenta.
public class SignalRGradeNotifier : IGradeNotificationChannel
{
    private readonly IHubContext<GradesHub> _hub;
    private readonly ILogger<SignalRGradeNotifier> _logger;

    public SignalRGradeNotifier(IHubContext<GradesHub> hub, ILogger<SignalRGradeNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task SendAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default)
    {
        try
        {
            await _hub.Clients.All.SendAsync(GradesHub.GradeIssued, gradeIssued, cancellationToken);
            await _hub.Clients.Group(GradesHub.StudentGroup(gradeIssued.StudentId))
                .SendAsync(GradesHub.GradeIssued, gradeIssued, cancellationToken);
        }
        catch (Exception ex)
        {
            // Ocena jest juz zapisana - nieudane powiadomienie nie moze wywalic zadania.
            _logger.LogWarning(ex, "Nie udalo sie rozeslac powiadomienia SignalR o ocenie {GradeId}.",
                gradeIssued.GradeId);
        }
    }
}
