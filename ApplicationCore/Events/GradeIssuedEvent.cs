using ApplicationCore.Models.University;

namespace ApplicationCore.Events;

/// Zdarzenie domenowe: wykladowca wystawil ocene.
///
/// Jedno zdarzenie, dwoch odbiorcow:
///  - SignalR - powiadomienie na zywo dla podlaczonych klientow
///  - RabbitMQ - kolejka statystyk konsumowana przez osobna aplikacje
public record GradeIssuedEvent(
    Guid GradeId,
    Guid StudentId,
    string StudentName,
    Guid CourseId,
    string CourseName,
    Guid LecturerId,
    string LecturerName,
    string AcademicYear,
    GradeValue Value,
    GradeType Type,
    DateOnly IssueDate,
    DateTime OccurredAt
);
