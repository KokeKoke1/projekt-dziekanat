using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace ApplicationCore.Services;

public class LecturerService : ILecturerService
{
    private readonly IUniversityUnitOfWork _uow;

    public LecturerService(IUniversityUnitOfWork uow) => _uow = uow;

    public async Task<List<LecturerSummaryDto>> GetAllAsync()
    {
        var lecturers = await _uow.Lecturers.FindAllAsync();
        return lecturers.Select(ToSummary).ToList();
    }

    public async Task<LecturerDetailDto?> GetByIdAsync(Guid id)
    {
        var lecturer = await _uow.Lecturers.FindByIdAsync(id);
        return lecturer is null ? null : ToDetail(lecturer);
    }

    public async Task<LecturerDetailDto> AddAsync(LecturerCreateDto dto)
    {
        var lecturer = new Lecturer
        {
            Title = dto.Title,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Pesel = dto.Pesel,
            Faculty = dto.Faculty
        };

        await _uow.Lecturers.AddAsync(lecturer);
        await _uow.SaveChangesAsync();
        return ToDetail(lecturer);
    }

    public async Task<LecturerDetailDto?> UpdateAsync(Guid id, LecturerUpdateDto dto)
    {
        var lecturer = await _uow.Lecturers.FindByIdAsync(id);
        if (lecturer is null) return null;

        lecturer.Title = dto.Title;
        lecturer.FirstName = dto.FirstName;
        lecturer.LastName = dto.LastName;
        lecturer.Email = dto.Email;
        lecturer.Faculty = dto.Faculty;

        await _uow.Lecturers.UpdateAsync(lecturer);
        await _uow.SaveChangesAsync();
        return ToDetail(lecturer);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        if (await _uow.Lecturers.FindByIdAsync(id) is null) return false;

        await _uow.Lecturers.RemoveByIdAsync(id);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static LecturerSummaryDto ToSummary(Lecturer l) =>
        new(l.Id, l.Title, l.FullName);

    private static LecturerDetailDto ToDetail(Lecturer l) =>
        new(l.Id, l.Title, l.FirstName, l.LastName, l.Email, l.Faculty);
}
