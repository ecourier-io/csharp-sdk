namespace Ecourier;

/// <summary>A delivery network that eCourier uses to exchange documents.</summary>
public readonly record struct Channel
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public Channel(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>PEPPOL is the global standard for electronic invoicing.</summary>
    public static Channel Peppol => new("Peppol");

    /// <summary>NemHandel is only used in Denmark.</summary>
    public static Channel NemHandel => new("NemHandel");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

