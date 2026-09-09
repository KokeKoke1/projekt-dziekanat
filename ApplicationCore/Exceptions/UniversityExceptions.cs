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

public class GradeNotFoundException : Exception
{
    public GradeNotFoundException(Guid id) : base($"Grade with id '{id}' was not found.") { }
}

/// Uzytkownik jest zalogowany, ale nie jest wlascicielem wpisu ani administratorem.
/// Mapowane na HTTP 403 - swiadomie nie uzywamy System.UnauthorizedAccessException,
/// zeby regula biznesowa nie zalezala od wyjatku frameworkowego.
public class ForbiddenOperationException : Exception
{
    public ForbiddenOperationException(string message) : base(message) { }
}
