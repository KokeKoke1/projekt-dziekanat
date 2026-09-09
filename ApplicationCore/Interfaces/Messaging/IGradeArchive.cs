using ApplicationCore.DTOs.University;

namespace ApplicationCore.Interfaces.Messaging;

/// Archiwum wystawionych ocen - model odczytowy trzymany poza baza relacyjna.
///
/// Sluzy raportowaniu (statystyki, srednie), a nie biezacej pracy dziekanatu.
/// Zrodlem prawdy pozostaje SQLite; archiwum jest zasilane zdarzeniem
/// GradeIssuedEvent i moze byc odtworzone od zera.
public interface IGradeArchive
{
    /// Czy archiwum jest skonfigurowane i dostepne.
    bool IsAvailable { get; }

    Task<List<ArchivedGradeDto>> GetAllAsync(int limit = 100, CancellationToken cancellationToken = default);

    Task<List<ArchivedGradeDto>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    Task<GradeStatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken = default);
}
