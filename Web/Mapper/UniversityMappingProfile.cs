using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using AutoMapper;

namespace BackendLab01.Mapper;

public class UniversityMappingProfile : Profile
{
    public UniversityMappingProfile()
    {
        CreateMap<Student, StudentSummaryDto>();
        CreateMap<Student, StudentDetailDto>()
            .ForMember(d => d.Grades, opt => opt.Ignore());
        CreateMap<StudentCreateDto, Student>();
        CreateMap<StudentUpdateDto, Student>();

        CreateMap<Lecturer, LecturerSummaryDto>()
            .ForMember(d => d.FullName, opt => opt.MapFrom(s => s.FullName));
        CreateMap<Lecturer, LecturerDetailDto>();
        CreateMap<LecturerCreateDto, Lecturer>();
        CreateMap<LecturerUpdateDto, Lecturer>();

        CreateMap<Grade, GradeSummaryDto>()
            .ForMember(d => d.CourseName, opt => opt.Ignore())
            .ForMember(d => d.LecturerName, opt => opt.Ignore())
            .ForMember(d => d.AcademicYear, opt => opt.Ignore());
        CreateMap<GradeCreateDto, Grade>();
    }
}
