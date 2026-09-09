using ApplicationCore.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Controllers;

[ApiController]
[Route("api/academic-years")]
[Produces("application/json")]
public class AcademicYearsController : ControllerBase
{
    private readonly IAcademicYearService _service;

    public AcademicYearsController(IAcademicYearService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<AcademicYearDto>>> GetAll()
        => Ok(await _service.GetAllAsync());

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<AcademicYearDto>> GetById(Guid id)
    {
        var year = await _service.GetByIdAsync(id);
        return year is null ? NotFound() : Ok(year);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOrAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<AcademicYearDto>> Create([FromBody] AcademicYearCreateDto dto)
    {
        var created = await _service.AddAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}

[ApiController]
[Route("api/degree-programs")]
[Produces("application/json")]
public class DegreeProgramsController : ControllerBase
{
    private readonly IDegreeProgramService _service;

    public DegreeProgramsController(IDegreeProgramService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<DegreeProgramDto>>> GetAll()
        => Ok(await _service.GetAllAsync());

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<DegreeProgramDto>> GetById(Guid id)
    {
        var program = await _service.GetByIdAsync(id);
        return program is null ? NotFound() : Ok(program);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOrAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<DegreeProgramDto>> Create([FromBody] DegreeProgramCreateDto dto)
    {
        var created = await _service.AddAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
