namespace Wolfgang.Gardening.Calculator.Web.Tests.Unit;

public class DisplayTests
{
    [Fact]
    public void Money_when_given_an_amount_formats_it_as_US_dollars()
    {
        Assert.Equal("$1,234.50", Display.Money(1234.5m));
    }



    public static TheoryData<decimal, string> InchesCases { get; } = new()
    {
        { 97.5m, "97.5 in" },
        { 27.97265625m, "28 in" },
        { 27.90625m, "27.9375 in" },
        { 11m, "11 in" },
        { 30.125m, "30.125 in" },
        { 30.375m, "30.375 in" },
        { 30.0625m, "30.0625 in" },
        { 30.03125m, "30.0625 in" },
    };



    [Theory]
    [MemberData(nameof(InchesCases))]
    public void Inches_when_given_a_length_rounds_to_the_nearest_sixteenth(decimal inches, string expected)
    {
        Assert.Equal(expected, Display.Inches(inches));
    }



    public static TheoryData<decimal, string> InchesAndFeetCases { get; } = new()
    {
        { 97.5m, "97.5 in (8 ft 1.5 in)" },
        { 96m, "96 in (8 ft)" },
        { 12m, "12 in (1 ft)" },
        { 11m, "11 in" },
        { 23.999m, "24 in (2 ft)" },
        { 30.125m, "30.125 in (2 ft 6.125 in)" },
    };



    [Theory]
    [MemberData(nameof(InchesAndFeetCases))]
    public void InchesAndFeet_when_given_a_length_adds_feet_and_inches_from_a_foot_up(decimal inches, string expected)
    {
        Assert.Equal(expected, Display.InchesAndFeet(inches));
    }



    public static TheoryData<decimal, LengthUnit, string> MeasureCases { get; } = new()
    {
        { 8m, LengthUnit.Feet, "8 ft" },
        { 30.5m, LengthUnit.Inches, "30.5 in" },
        { 30.0625m, LengthUnit.Inches, "30.0625 in" },
        { 8.125m, LengthUnit.Feet, "8.125 ft" },
    };



    [Theory]
    [MemberData(nameof(MeasureCases))]
    public void Measure_when_given_a_length_and_unit_formats_it(decimal value, LengthUnit unit, string expected)
    {
        Assert.Equal(expected, Display.Measure(value, unit));
    }



    [Fact]
    public void Measure_when_the_value_has_trailing_zeros_drops_them()
    {
        Assert.Equal("8.5 ft", Display.Measure(8.500m, LengthUnit.Feet));
    }



    [Fact]
    public void Measure_when_unit_is_undefined_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Display.Measure(1m, (LengthUnit)99));
    }



    [Fact]
    public void Measure_when_unit_is_undefined_says_why()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Display.Measure(1m, (LengthUnit)99));

        Assert.StartsWith("Unknown length unit.", exception.Message, StringComparison.Ordinal);
    }



    [Fact]
    public void Feet_when_given_inches_converts_to_feet()
    {
        Assert.Equal("8 ft", Display.Feet(96m));
    }



    [Fact]
    public void CubicFeet_when_given_a_volume_rounds_to_two_places()
    {
        Assert.Equal("27.97 cu ft", Display.CubicFeet(27.97265625m));
    }



    [Fact]
    public void CubicFeet_when_the_volume_is_a_half_cent_rounds_away_from_zero()
    {
        Assert.Equal("30.13 cu ft", Display.CubicFeet(30.125m));
    }



    [Theory]
    [InlineData(Treatment.PressureTreated, "pressure-treated 2x6")]
    [InlineData(Treatment.Untreated, "untreated 2x6")]
    public void Kind_when_given_a_kind_names_its_treatment_and_profile(Treatment treatment, string expected)
    {
        Assert.Equal(expected, Display.Kind(new LumberKind(BoardProfile.TwoBySix, treatment)));
    }



    [Fact]
    public void Kind_when_kind_is_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Display.Kind(null!));
    }



    [Fact]
    public void Kind_when_treatment_is_undefined_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Display.Kind(new LumberKind(BoardProfile.TwoBySix, (Treatment)99)));
    }



    [Theory]
    [InlineData(PiecePurpose.LengthWall, "Length walls")]
    [InlineData(PiecePurpose.WidthWall, "Width walls")]
    [InlineData(PiecePurpose.CornerPost, "Corner posts")]
    public void Purpose_when_given_a_purpose_describes_it(PiecePurpose purpose, string expected)
    {
        Assert.Equal(expected, Display.Purpose(purpose));
    }



    [Fact]
    public void Purpose_when_purpose_is_undefined_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Display.Purpose((PiecePurpose)99));
    }



    [Fact]
    public void Purpose_when_purpose_is_undefined_says_why()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Display.Purpose((PiecePurpose)99));

        Assert.StartsWith("Unknown piece purpose.", exception.Message, StringComparison.Ordinal);
    }



    [Fact]
    public void Kind_when_treatment_is_undefined_says_why()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>
        (
            () => Display.Kind(new LumberKind(BoardProfile.TwoBySix, (Treatment)99))
        );

        Assert.StartsWith("Unknown treatment.", exception.Message, StringComparison.Ordinal);
    }
}
