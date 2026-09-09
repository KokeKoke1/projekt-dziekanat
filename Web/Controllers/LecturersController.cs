using ApplicationCore.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Controllers;

[ApiController]
[Route("api/lecturers")]
[Produces("application/json")]
public class LecturersController : ControllerBase
{
    private readonly ILecturerService _service;

    public LecturersController(ILecturerService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<LecturerSummaryDto>>> GetAll()
        => Ok(await _service.GetAllAsync());

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<LecturerDetailDto>> GetById(Guid id)
    {
        var lecturer = await _service.GetByIdAsync(id);
        return lecturer is null ? NotFound() : Ok(lecturer);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOrAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<LecturerDetailDto>> Create([FromBody] LecturerCreateDto dto)
    {
        var created = await _service.AddAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AppPolicies.StaffOrAdmin)]
    public async Task<ActionResult<LecturerDetailDto>> Update(Guid id, [FromBody] LecturerUpdateDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    public async Task<IActionResult> Delete(Guid id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
