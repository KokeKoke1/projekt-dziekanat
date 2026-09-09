using ApplicationCore.Models.University;
using Xunit;

namespace UnitTest.University;

/// Testy rozszerzen skali ocen (Lab 2).
public class GradeExtensionsTest
{
    [Theory]
    [InlineData(GradeValue.Grade20, 2.0, "niedostateczny")]
    [InlineData(GradeValue.Grade30, 3.0, "dostateczny")]
    [InlineData(GradeValue.Grade35, 3.5, "dostateczny plus")]
    [InlineData(GradeValue.Grade40, 4.0, "dobry")]
    [InlineData(GradeValue.Grade45, 4.5, "dobry plus")]
    [InlineData(GradeValue.Grade50, 5.0, "bardzo dobry")]
    public void ValueAndPolishName_MapEveryGrade(GradeValue grade, double expectedValue, string expectedName)
    {
        Assert.Equal(expectedValue, grade.Value(), precision: 2);
        Assert.Equal(expectedName, grade.PolishName());
    }

    [Fact]
    public void IsPassing_OnlyGrade20IsFailing()
    {
        Assert.False(GradeValue.Grade20.IsPassing());
        Assert.All(GradeExtensions.GradeValues().Where(g => g != GradeValue.Grade20),
            g => Assert.True(g.IsPassing()));
    }

    [Fact]
    public void GradeValues_ReturnsAllSixGrades()
    {
        Assert.Equal(6, GradeExtensions.GradeValues().Count);
    }

    [Theory]
    [InlineData(2.0, GradeValue.Grade20)]
    [InlineData(3.5, GradeValue.Grade35)]
    [InlineData(4.5, GradeValue.Grade45)]
    [InlineData(5.0, GradeValue.Grade50)]
    public void Parse_AcceptsValidGrades(double value, GradeValue expected)
    {
        Assert.Equal(expected, GradeExtensions.Parse(value));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(1.5)]
    [InlineData(3.75)]
    [InlineData(0)]
    public void Parse_RejectsValuesOutsideScale(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GradeExtensions.Parse(value));
    }

    [Fact]
    public void TryParse_ReportsFailureWithoutThrowing()
    {
        Assert.False(GradeExtensions.TryParse(3.75, out _));
        Assert.True(GradeExtensions.TryParse(3.5, out var grade));
        Assert.Equal(GradeValue.Grade35, grade);
    }
}
