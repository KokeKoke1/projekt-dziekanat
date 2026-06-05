namespace ApplicationCore.Exceptions;

public class StudentNotFoundException : Exception
{
    public StudentNotFoundException(Guid id) : base($"Student with id '{id}' was not found.") { }
}

public class LecturerNotFoundException : Exception
{
    public LecturerNotFoundException(Guid id) : base($"Lecturer with id '{id}' was not found.") { }
}

public class CourseNotFoundException : Exception
{
    public CourseNotFoundException(Guid id) : base($"Course with id '{id}' was not found.") { }
}

public class AcademicYearNotFoundException : Exception
{
    public AcademicYearNotFoundException(Guid id) : base($"Academic year with id '{id}' was not found.") { }
}
