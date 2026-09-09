namespace Infrastructure.Mongo;

public class MongoSettings
{
    public const string SectionName = "MongoDb";

    /// Gdy false, aplikacja nie laczy sie z Mongo, a endpointy /api/v2/grades
    /// zwracaja 503 z czytelnym komunikatem zamiast sie wywracac.
    public bool Enabled { get; set; }

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string Database { get; set; } = "dziekanat";
    public string GradesCollection { get; set; } = "grades";
}
