using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Controllers;

/// Model odczytowy ocen oparty na MongoDB (Lab 8 - MongoDB).
///
/// Wersja v2 celowo obok v1: v1 obsluguje biezaca prace dziekanatu na SQLite,
/// v2 sluzy raportowaniu i moze byc odtworzona z bazy glownej.
///
/// Gdy MongoDB jest wylaczone w konfiguracji, endpointy zwracaja 503 z instrukcja,
/// zamiast wywracac sie wyjatkiem polaczenia.
[ApiController]
[Route("api/v2/grades")]
[Produces("application/json")]
public class GradeArchiveController : ControllerBase
{
    private readonly IGradeArchive _archive;

    public GradeArchiveController(IGradeArchive archive) => _archive = archive;

    private ObjectResult MongoUnavailable() => Problem(
        title: "Archiwum MongoDB niedostępne",
        detail: "Ustaw MongoDb:Enabled na true i uruchom bazę: docker compose up -d mongo",
        statusCode: StatusCodes.Status503ServiceUnavailable);

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArchivedGradeDto>>> GetAll(
        [FromQuery] int limit = 100, CancellationToken cancellationToken = default)
    {
        if (!_archive.IsAvailable) return MongoUnavailable();
        return Ok(await _archive.GetAllAsync(limit, cancellationToken));
    }

    [HttpGet("student/{studentId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArchivedGradeDto>>> GetByStudent(
        Guid studentId, CancellationToken cancellationToken = default)
    {
        if (!_archive.IsAvailable) return MongoUnavailable();
        return Ok(await _archive.GetByStudentAsync(studentId, cancellationToken));
    }

    [HttpGet("statistics")]
    [AllowAnonymous]
    public async Task<ActionResult<GradeStatisticsDto>> GetStatistics(
        CancellationToken cancellationToken = default)
    {
        if (!_archive.IsAvailable) return MongoUnavailable();
        return Ok(await _archive.GetStatisticsAsync(cancellationToken));
    }
}
