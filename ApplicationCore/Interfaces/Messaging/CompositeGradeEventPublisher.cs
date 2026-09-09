using ApplicationCore.Events;

namespace ApplicationCore.Interfaces.Messaging;

/// Rozsyla zdarzenie do wszystkich wlaczonych kanalow (SignalR, RabbitMQ, ...).
///
/// Awaria jednego kanalu nie blokuje pozostalych ani nie przerywa zadania HTTP.
/// Kazdy kanal radzi sobie z bledami sam - to jest ostatnia siatka bezpieczenstwa
/// na wypadek, gdyby ktorys tego nie zrobil.
public sealed class CompositeGradeEventPublisher : IGradeEventPublisher
{
    private readonly IEnumerable<IGradeNotificationChannel> _channels;

    public CompositeGradeEventPublisher(IEnumerable<IGradeNotificationChannel> channels)
        => _channels = channels;

    public async Task PublishAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default)
    {
        foreach (var channel in _channels)
        {
            try
            {
                await channel.SendAsync(gradeIssued, cancellationToken);
            }
            catch
            {
                // celowo pomijane - powiadomienie nie moze wywrocic wystawienia oceny
            }
        }
    }
}
