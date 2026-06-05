using System.Security.Claims;
using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Controllers;

[ApiController]
[Route("api/students")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService) => _studentService = studentService;

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResultDto<StudentSummaryDto>>> GetAll(
        [FromQuery] int page = 1, [FromQuery] int size = 10)
        => Ok(await _studentService.GetPagedAsync(page, size));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<StudentDetailDto>> GetById(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();
        return Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentSummaryDto>> Create([FromBody] StudentCreateDto dto)
    {
        var created = await _studentService.AddStudentAsync(dto, CurrentUserId);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<StudentSummaryDto>> Update(Guid id, [FromBody] StudentUpdateDto dto)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();

        if (!IsAdmin && student.CreatedByUserId != CurrentUserId)
            return Forbid();

        var updated = await _studentService.UpdateStudentAsync(id, dto);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();

        if (!IsAdmin && student.CreatedByUserId != CurrentUserId)
            return Forbid();

        await _studentService.DeleteStudentAsync(id);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/grades")]
    public async Task<ActionResult<GradeSummaryDto>> AddGrade(Guid studentId, [FromBody] GradeCreateDto dto)
    {
        var grade = await _studentService.AddGradeAsync(studentId, dto, CurrentUserId);
        return CreatedAtAction(nameof(GetGrades), new { studentId }, grade);
    }

    [HttpGet("{studentId:guid}/grades")]
    [AllowAnonymous]
    public async Task<ActionResult<List<GradeSummaryDto>>> GetGrades(Guid studentId)
        => Ok(await _studentService.GetGradesAsync(studentId));

    [HttpPut("{studentId:guid}/grades/{gradeId:guid}")]
    public async Task<ActionResult<GradeSummaryDto>> UpdateGrade(
        Guid studentId, Guid gradeId, [FromBody] GradeUpdateDto dto)
    {
        var updated = await _studentService.UpdateGradeAsync(studentId, gradeId, dto, CurrentUserId, IsAdmin);
        if (updated is null) return NotFound();
        return Ok(updated);
    }
}
