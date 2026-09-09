namespace Infrastructure.Messaging;

public class RabbitMqSettings
{
    public const string SectionName = "RabbitMq";

    /// Gdy false, aplikacja w ogole nie probuje laczyc sie z brokerem.
    /// Dzieki temu projekt uruchamia sie normalnie bez Dockera.
    public bool Enabled { get; set; }

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string QueueName { get; set; } = "grade-statistics";
}
