using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<StudentSummaryDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int size = 10)
    {
        var result = await _studentService.GetPagedAsync(page, size);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentDetailDto>> GetById(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();
        return Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentSummaryDto>> Create([FromBody] StudentCreateDto dto)
    {
        var created = await _studentService.AddStudentAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<StudentSummaryDto>> Update(Guid id, [FromBody] StudentUpdateDto dto)
    {
        var updated = await _studentService.UpdateStudentAsync(id, dto);
        if (updated is null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _studentService.DeleteStudentAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpPost("{studentId:guid}/grades")]
    public async Task<ActionResult<GradeSummaryDto>> AddGrade(Guid studentId, [FromBody] GradeCreateDto dto)
    {
        var grade = await _studentService.AddGradeAsync(studentId, dto);
        return CreatedAtAction(nameof(GetGrades), new { studentId }, grade);
    }

    [HttpGet("{studentId:guid}/grades")]
    public async Task<ActionResult<List<GradeSummaryDto>>> GetGrades(Guid studentId)
    {
        var grades = await _studentService.GetGradesAsync(studentId);
        return Ok(grades);
    }

    [HttpPut("{studentId:guid}/grades/{gradeId:guid}")]
    public async Task<ActionResult<GradeSummaryDto>> UpdateGrade(
        Guid studentId, Guid gradeId, [FromBody] GradeUpdateDto dto)
    {
        var updated = await _studentService.UpdateGradeAsync(studentId, gradeId, dto);
        if (updated is null) return NotFound();
        return Ok(updated);
    }
}
