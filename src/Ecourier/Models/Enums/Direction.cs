namespace Ecourier;

/// <summary>Whether a document was sent or received.</summary>
public readonly record struct Direction
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public Direction(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>You are sending this document.</summary>
    public static Direction Send => new("Send");

    /// <summary>You are receiving this document.</summary>
    public static Direction Receive => new("Receive");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

