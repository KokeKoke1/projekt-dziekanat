namespace ApplicationCore.Models.University;

public static class GradeExtensions
{
    /// Ocena jako liczba w skali 2.0 - 5.0.
    public static double Value(this GradeValue grade) => (int)grade / 10.0;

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

    /// Czy ocena jest pozytywna (wszystko powyzej 2.0).
    public static bool IsPassing(this GradeValue grade) => grade != GradeValue.Grade20;

    /// Wszystkie dopuszczalne wartosci ocen - jedno zrodlo prawdy dla
    /// walidatorow i dokumentacji, zamiast powtarzanej recznie listy.
    public static IReadOnlyList<GradeValue> GradeValues() =>
        Enum.GetValues<GradeValue>();

    /// Zamienia liczbe w skali 2.0 - 5.0 na wartosc enuma.
    /// Rzuca ArgumentOutOfRangeException dla wartosci spoza skali (np. 3.75 albo 7).
    public static GradeValue Parse(double value)
    {
        if (!TryParse(value, out var grade))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value,
                $"Dopuszczalne oceny: {string.Join(", ", GradeValues().Select(g => g.Value().ToString("0.0")))}.");
        }

        return grade;
    }

    public static bool TryParse(double value, out GradeValue grade)
    {
        // Mnozymy przez 10 i zaokraglamy, zeby 3.5 nie rozjechalo sie
        // na 34.999... przy arytmetyce zmiennoprzecinkowej.
        var scaled = (int)Math.Round(value * 10, MidpointRounding.AwayFromZero);

        if (Enum.IsDefined(typeof(GradeValue), scaled))
        {
            grade = (GradeValue)scaled;
            return true;
        }

        grade = default;
        return false;
    }
}
