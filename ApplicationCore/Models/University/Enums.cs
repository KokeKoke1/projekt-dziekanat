namespace ApplicationCore.Models.University;

public enum GradeValue
{
    Grade20 = 20,
    Grade30 = 30,
    Grade35 = 35,
    Grade40 = 40,
    Grade45 = 45,
    Grade50 = 50
}

public enum GradeType
{
    Exam,
    Credit,
    CreditWithGrade
}

public enum StudentStatus
{
    Active,
    Suspended,
    Graduated,
    Expelled
}
