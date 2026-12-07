namespace Ecourier;

/// <summary>Whether something is on the live network or the test network. The API key selects the mode.</summary>
public readonly record struct Mode
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public Mode(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>Documents are sent to real recipients.</summary>
    public static Mode Live => new("Live");

    /// <summary>Documents are still sent, but only in the test version of the selected channel.</summary>
    public static Mode Test => new("Test");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

