using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace StatisticsWorker;

/// Konsument kolejki statystyk dziekanatu.
///
/// Nasluchuje wiadomosci publikowanych przez API przy kazdym wystawieniu oceny
/// i wypisuje na biezaco statystyki: srednia ocen oraz rozklad per przedmiot.
///
/// Uruchomienie:
///   dotnet run --project StatisticsWorker
///
/// Adres brokera mozna nadpisac zmiennymi RABBITMQ_HOST / RABBITMQ_QUEUE.
public static class Program
{
    private static readonly List<GradeStatisticMessage> Received = [];

    public static void Main()
    {
        var host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
        var queue = Environment.GetEnvironmentVariable("RABBITMQ_QUEUE") ?? "grade-statistics";

        Console.WriteLine("=== Dziekanat - konsument statystyk ocen ===");
        Console.WriteLine($"Broker: {host}, kolejka: {queue}");

        IConnection connection;
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = host,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };
            connection = factory.CreateConnection("dziekanat-statistics-worker");
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine($"Nie udalo sie polaczyc z RabbitMQ na {host}:5672 - {ex.Message}");
            Console.WriteLine("Uruchom brokera: docker compose up -d rabbitmq");
            Environment.ExitCode = 1;
            return;
        }

        using (connection)
        using (var channel = connection.CreateModel())
        {
            channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false, arguments: null);

            // Bez tego broker wysypuje wszystkie oczekujace wiadomosci naraz
            // do pierwszego konsumenta, zamiast rozkladac je po potwierdzeniach.
            channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

            var consumer = new EventingBasicConsumer(channel);
            consumer.Received += (_, args) => Handle(channel, args);

            channel.BasicConsume(queue, autoAck: false, consumer: consumer);

            Console.WriteLine("Czekam na oceny. Zatrzymanie: Ctrl+C.");
            Console.WriteLine();

            var stop = new ManualResetEventSlim(false);
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Set(); };
            stop.Wait();
        }

        Console.WriteLine();
        Console.WriteLine($"Zakonczono. Odebranych ocen w tej sesji: {Received.Count}");
    }

    private static void Handle(IModel channel, BasicDeliverEventArgs args)
    {
        try
        {
            var json = Encoding.UTF8.GetString(args.Body.ToArray());
            var message = JsonSerializer.Deserialize<GradeStatisticMessage>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (message is null)
            {
                // Nieczytelnej wiadomosci nie ma sensu ponawiac - odrzucamy bez requeue,
                // zeby nie krazyla w kolejce w nieskonczonosc.
                channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            Received.Add(message);

            Console.WriteLine($"[{message.OccurredAt:HH:mm:ss}] {message.StudentName}");
            Console.WriteLine($"    {message.CourseName} ({message.LecturerName}, {message.AcademicYear})");
            Console.WriteLine($"    ocena: {message.Value:0.0}  typ: {message.Type}  wystawiona: {message.IssueDate}");

            PrintStatistics();

            channel.BasicAck(args.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Blad przetwarzania wiadomosci: {ex.Message}");
            channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private static void PrintStatistics()
    {
        Console.WriteLine($"    --- lacznie ocen: {Received.Count}, srednia: {Received.Average(g => g.Value):0.00}");

        foreach (var group in Received.GroupBy(g => g.CourseName).OrderBy(g => g.Key))
        {
            Console.WriteLine($"        {group.Key}: {group.Count()} szt., srednia {group.Average(g => g.Value):0.00}");
        }

        Console.WriteLine();
    }
}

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
