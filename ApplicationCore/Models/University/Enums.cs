namespace ApplicationCore.Models.University;

/// Wartosc oceny w skali WSEI. Liczba to ocena razy 10, dzieki czemu
/// polowkowe oceny (3.5, 4.5) mieszcza sie w enumie calkowitoliczbowym.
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

/// Stopien studiow (kierunku).
public enum DegreeType
{
    Bachelor,   // licencjat
    Engineer,   // inzynier
    Master,     // magister
    Doctoral    // doktorat
}

/// Forma zaliczenia przedmiotu.
public enum CompletionType
{
    Exam,             // egzamin
    Credit,           // zaliczenie
    CreditWithGrade,  // zaliczenie z ocena
    Project           // projekt
}

public enum Semester
{
    Winter,
    Summer
}
