using ApplicationCore.DTOs.University;
using ApplicationCore.Events;
using ApplicationCore.Interfaces.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Infrastructure.Mongo;

/// Archiwum ocen w MongoDB.
///
/// Pelni dwie role naraz:
///  - kanal powiadomien (IGradeNotificationChannel) - zapisuje kazda wystawiona ocene
///  - model odczytowy (IGradeArchive) - obsluguje raporty pod /api/v2/grades
///
/// Zapis jest fail-soft: niedostepny Mongo nie moze przerwac wystawiania oceny,
/// bo zrodlem prawdy jest SQLite, a archiwum da sie odtworzyc.
public sealed class MongoGradeArchive : IGradeNotificationChannel, IGradeArchive
{
    private readonly MongoSettings _settings;
    private readonly ILogger<MongoGradeArchive> _logger;
    private readonly IMongoCollection<GradeArchiveDocument>? _collection;

    public MongoGradeArchive(IOptions<MongoSettings> settings, ILogger<MongoGradeArchive> logger)
    {
        _settings = settings.Value;
        _logger = logger;

        if (!_settings.Enabled) return;

        try
        {
            var client = new MongoClient(_settings.ConnectionString);
            var database = client.GetDatabase(_settings.Database);
            _collection = database.GetCollection<GradeArchiveDocument>(_settings.GradesCollection);
        }
        catch (Exception ex)
        {
            // Konstruktor MongoClient nie laczy sie od razu, ale zly connection string
            // rzuca juz tutaj - lepiej to zlapac niz wywrocic start aplikacji.
            _logger.LogWarning(ex, "Nie udalo sie skonfigurowac klienta MongoDB.");
        }
    }

    public bool IsAvailable => _collection is not null;

    public async Task SendAsync(GradeIssuedEvent gradeIssued, CancellationToken cancellationToken = default)
    {
        if (_collection is null) return;

        try
        {
            var document = new GradeArchiveDocument
            {
                GradeId = gradeIssued.GradeId,
                StudentId = gradeIssued.StudentId,
                StudentName = gradeIssued.StudentName,
                CourseName = gradeIssued.CourseName,
                LecturerName = gradeIssued.LecturerName,
                AcademicYear = gradeIssued.AcademicYear,
                Value = (int)gradeIssued.Value / 10.0,
                Type = gradeIssued.Type.ToString(),
                IssueDate = gradeIssued.IssueDate.ToString("yyyy-MM-dd"),
                ArchivedAt = gradeIssued.OccurredAt
            };

            await _collection.InsertOneAsync(document, options: null, cancellationToken);
            _logger.LogInformation("Zarchiwizowano ocene {GradeId} w MongoDB.", gradeIssued.GradeId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Nie udalo sie zarchiwizowac oceny {GradeId} w MongoDB. " +
                "Ocena jest zapisana w bazie glownej.", gradeIssued.GradeId);
        }
    }

    public async Task<List<ArchivedGradeDto>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        if (_collection is null) return [];

        var documents = await _collection
            .Find(FilterDefinition<GradeArchiveDocument>.Empty)
            .SortByDescending(d => d.ArchivedAt)
            .Limit(limit)
            .ToListAsync(cancellationToken);

        return documents.Select(ToDto).ToList();
    }

    public async Task<List<ArchivedGradeDto>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        if (_collection is null) return [];

        var documents = await _collection
            .Find(d => d.StudentId == studentId)
            .SortByDescending(d => d.ArchivedAt)
            .ToListAsync(cancellationToken);

        return documents.Select(ToDto).ToList();
    }

    public async Task<GradeStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        if (_collection is null) return new GradeStatisticsDto(0, 0, []);

        // Agregacja po stronie Mongo - nie sciagamy calej kolekcji do pamieci.
        var byCourse = await _collection.Aggregate()
            .Group(d => d.CourseName, g => new
            {
                CourseName = g.Key,
                Count = g.Count(),
                Average = g.Average(d => d.Value),
                Min = g.Min(d => d.Value),
                Max = g.Max(d => d.Value)
            })
            .SortByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var total = byCourse.Sum(c => c.Count);
        var overallAverage = total == 0
            ? 0
            : byCourse.Sum(c => c.Average * c.Count) / total;

        return new GradeStatisticsDto(
            total,
            Math.Round(overallAverage, 2),
            byCourse.Select(c => new CourseStatisticsDto(
                c.CourseName, c.Count, Math.Round(c.Average, 2), c.Min, c.Max)).ToList());
    }

    private static ArchivedGradeDto ToDto(GradeArchiveDocument d) =>
        new(d.GradeId, d.StudentId, d.StudentName, d.CourseName, d.LecturerName,
            d.AcademicYear, d.Value, d.Type,
            DateOnly.TryParse(d.IssueDate, out var date) ? date : default,
            d.ArchivedAt);
}

/// Uzywane, gdy MongoDB jest wylaczone w konfiguracji.
public sealed class UnavailableGradeArchive : IGradeArchive
{
    public bool IsAvailable => false;

    public Task<List<ArchivedGradeDto>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<ArchivedGradeDto>());

    public Task<List<ArchivedGradeDto>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<ArchivedGradeDto>());

    public Task<GradeStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new GradeStatisticsDto(0, 0, []));
}
