using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Infrastructure.Mongo;

/// Dokument archiwum oceny w MongoDB.
///
/// Celowo zdenormalizowany - trzyma nazwy przedmiotu i wykladowcy zamiast
/// identyfikatorow, zeby raport nie wymagal joinow ani odpytywania SQLite.
[BsonIgnoreExtraElements]
public class GradeArchiveDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("gradeId")]
    [BsonRepresentation(BsonType.String)]
    public Guid GradeId { get; set; }

    [BsonElement("studentId")]
    [BsonRepresentation(BsonType.String)]
    public Guid StudentId { get; set; }

    [BsonElement("studentName")]
    public string StudentName { get; set; } = string.Empty;

    [BsonElement("courseName")]
    public string CourseName { get; set; } = string.Empty;

    [BsonElement("lecturerName")]
    public string LecturerName { get; set; } = string.Empty;

    [BsonElement("academicYear")]
    public string AcademicYear { get; set; } = string.Empty;

    /// Ocena w skali 2.0-5.0 (enum GradeValue podzielony przez 10).
    [BsonElement("value")]
    public double Value { get; set; }

    [BsonElement("type")]
    public string Type { get; set; } = string.Empty;

    [BsonElement("issueDate")]
    public string IssueDate { get; set; } = string.Empty;

    [BsonElement("archivedAt")]
    public DateTime ArchivedAt { get; set; }
}
