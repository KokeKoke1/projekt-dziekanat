using ApplicationCore.Events;

namespace ApplicationCore.Interfaces.Messaging;

/// Publikacja zdarzenia o wystawieniu oceny - to widzi warstwa aplikacji.
/// W praktyce implementuje to CompositeGradeEventPublisher.
public interface IGradeEventPublisher
{
    Task PublishAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default);
}

/// Pojedynczy kanal powiadomien (SignalR, RabbitMQ, ...).
///
/// Osobny interfejs, zeby kontener DI mogl wstrzyknac WSZYSTKIE kanaly do
/// kompozytu. Gdyby kanaly rejestrowaly sie jako IGradeEventPublisher,
/// zwykle wstrzykniecie tego interfejsu dostaloby tylko ostatnia rejestracje.
///
/// Implementacje sa "fail-soft": awaria brokera czy brak podlaczonych klientow
/// nie moze wywrocic zapisu oceny. Ocena jest juz w bazie - powiadomienie to
/// efekt uboczny, nie czesc transakcji.
public interface IGradeNotificationChannel
{
    Task SendAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default);
}

/// Uzywany, gdy nie skonfigurowano zadnego kanalu powiadomien.
public sealed class NullGradeEventPublisher : IGradeEventPublisher
{
    public Task PublishAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
