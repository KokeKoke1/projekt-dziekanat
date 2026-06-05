namespace ApplicationCore.Models.University;

public static class GradeExtensions
{
    public static string PolishName(this GradeValue grade) => grade switch
    {
        GradeValue.Grade20 => "niedostateczny",
        GradeValue.Grade30 => "dostateczny",
        GradeValue.Grade35 => "dostateczny plus",
        GradeValue.Grade40 => "dobry",
        GradeValue.Grade45 => "dobry plus",
        GradeValue.Grade50 => "bardzo dobry",
        _ => "nieznana"
    };
}
