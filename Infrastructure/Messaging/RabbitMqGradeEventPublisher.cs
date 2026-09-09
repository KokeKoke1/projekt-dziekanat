using System.Text;
using System.Text.Json;
using ApplicationCore.Events;
using ApplicationCore.Interfaces.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Infrastructure.Messaging;

/// Publikuje zdarzenie o wystawionej ocenie do kolejki RabbitMQ.
///
/// Polaczenie jest nawiazywane leniwie przy pierwszej publikacji i podtrzymywane
/// (klasa rejestrowana jako singleton) - otwieranie polaczenia TCP przy kazdej
/// ocenie byloby marnotrawstwem.
///
/// Brak dzialajacego brokera jest logowany jako ostrzezenie i nie przerywa
/// zadania: ocena zostala juz zapisana w bazie, a statystyki sa dodatkiem.
public sealed class RabbitMqGradeEventPublisher : IGradeNotificationChannel, IDisposable
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqGradeEventPublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;
    private IModel? _channel;
    private bool _disposed;

    public RabbitMqGradeEventPublisher(
        IOptions<RabbitMqSettings> settings,
        ILogger<RabbitMqGradeEventPublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled || _disposed) return;

        try
        {
            var channel = await EnsureChannelAsync(cancellationToken);
            if (channel is null) return;

            var payload = new GradeStatisticMessage(
                gradeIssued.GradeId,
                gradeIssued.StudentId,
                gradeIssued.StudentName,
                gradeIssued.CourseName,
                gradeIssued.LecturerName,
                gradeIssued.AcademicYear,
                (int)gradeIssued.Value / 10.0,
                gradeIssued.Type.ToString(),
                gradeIssued.IssueDate.ToString("yyyy-MM-dd"),
                gradeIssued.OccurredAt);

            var body = JsonSerializer.SerializeToUtf8Bytes(payload);

            var properties = channel.CreateBasicProperties();
            properties.ContentType = "application/json";
            properties.DeliveryMode = 2; // trwale - przetrwa restart brokera
            properties.MessageId = gradeIssued.GradeId.ToString();

            channel.BasicPublish(
                exchange: string.Empty,
                routingKey: _settings.QueueName,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Opublikowano ocene {GradeId} do kolejki {Queue}.",
                gradeIssued.GradeId, _settings.QueueName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Nie udalo sie opublikowac oceny {GradeId} do RabbitMQ ({Host}:{Port}). " +
                "Ocena jest zapisana w bazie - pominieto tylko statystyki.",
                gradeIssued.GradeId, _settings.HostName, _settings.Port);

            ResetConnection();
        }
    }

    private async Task<IModel?> EnsureChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true }) return _channel;

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is { IsOpen: true }) return _channel;

            ResetConnection();

            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };

            _connection = factory.CreateConnection("dziekanat-api");
            _channel = _connection.CreateModel();
            _channel.QueueDeclare(
                queue: _settings.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            return _channel;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private void ResetConnection()
    {
        try { _channel?.Dispose(); } catch { /* ignorowane */ }
        try { _connection?.Dispose(); } catch { /* ignorowane */ }
        _channel = null;
        _connection = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ResetConnection();
        _connectionLock.Dispose();
    }
}

/// Ksztalt wiadomosci na kolejce. Celowo plaski i bez typow domenowych -
/// konsument to osobna aplikacja, ktora nie zna encji dziekanatu.
public record GradeStatisticMessage(
    Guid GradeId,
    Guid StudentId,
    string StudentName,
    string CourseName,
    string LecturerName,
    string AcademicYear,
    double Value,
    string Type,
    string IssueDate,
    DateTime OccurredAt
);
