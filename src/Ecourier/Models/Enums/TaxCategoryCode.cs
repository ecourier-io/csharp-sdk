namespace Ecourier;

/// <summary>Tax category codes based on UN/EDIFACT UNCL5305 (Peppol BIS 3.0).</summary>
public readonly record struct TaxCategoryCode
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public TaxCategoryCode(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>The code <c>S</c>, which takes a percent above 0.</summary>
    public static TaxCategoryCode S => new("S");

    /// <summary>The code <c>AA</c>, which takes a percent above 0.</summary>
    public static TaxCategoryCode AA => new("AA");

    /// <summary>The code <c>Z</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode Z => new("Z");

    /// <summary>The code <c>E</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode E => new("E");

    /// <summary>The code <c>AE</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode AE => new("AE");

    /// <summary>The code <c>K</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode K => new("K");

    /// <summary>The code <c>G</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode G => new("G");

    /// <summary>The code <c>O</c>, which takes a percent of 0.</summary>
    public static TaxCategoryCode O => new("O");

    /// <summary>The code <c>L</c>, which takes a percent above 0.</summary>
    public static TaxCategoryCode L => new("L");

    /// <summary>The code <c>M</c>, which takes a percent above 0.</summary>
    public static TaxCategoryCode M => new("M");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

