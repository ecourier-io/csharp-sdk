namespace Ecourier;

/// <summary>ISO 639-1 language codes.</summary>
public readonly record struct Locale
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public Locale(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>Danish.</summary>
    public static Locale DA => new("da");

    /// <summary>German.</summary>
    public static Locale DE => new("de");

    /// <summary>English.</summary>
    public static Locale EN => new("en");

    /// <summary>Norwegian (Bokmål).</summary>
    public static Locale NB => new("nb");

    /// <summary>Swedish.</summary>
    public static Locale SV => new("sv");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

