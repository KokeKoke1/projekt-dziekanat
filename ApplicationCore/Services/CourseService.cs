using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace ApplicationCore.Services;

public class CourseService : ICourseService
{
    private readonly IUniversityUnitOfWork _uow;

    public CourseService(IUniversityUnitOfWork uow) => _uow = uow;

    public async Task<List<CourseDto>> GetAllAsync()
    {
        var courses = await _uow.Courses.FindAllAsync();
        return courses.Select(ToDto).ToList();
    }

    public async Task<CourseDto?> GetByIdAsync(Guid id)
    {
        var course = await _uow.Courses.FindByIdAsync(id);
        return course is null ? null : ToDto(course);
    }

    public async Task<CourseDto> AddAsync(CourseCreateDto dto)
    {
        var course = new Course { Name = dto.Name, Code = dto.Code, Ects = dto.Ects };

        await _uow.Courses.AddAsync(course);
        await _uow.SaveChangesAsync();
        return ToDto(course);
    }

    public async Task<CourseDto?> UpdateAsync(Guid id, CourseUpdateDto dto)
    {
        var course = await _uow.Courses.FindByIdAsync(id);
        if (course is null) return null;

        course.Name = dto.Name;
        course.Code = dto.Code;
        course.Ects = dto.Ects;

        await _uow.Courses.UpdateAsync(course);
        await _uow.SaveChangesAsync();
        return ToDto(course);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        if (await _uow.Courses.FindByIdAsync(id) is null) return false;

        await _uow.Courses.RemoveByIdAsync(id);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static CourseDto ToDto(Course c) => new(c.Id, c.Name, c.Code, c.Ects);
}
