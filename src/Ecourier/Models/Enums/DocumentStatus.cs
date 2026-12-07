namespace Ecourier;

/// <summary>The delivery status of a document.</summary>
public readonly record struct DocumentStatus
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public DocumentStatus(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>Document is pending to be delivered.</summary>
    public static DocumentStatus Pending => new("Pending");

    /// <summary>Document has been received into eCourier, but not yet marked as delivered by the recipient.</summary>
    public static DocumentStatus Ready => new("Ready");

    /// <summary>Document has been delivered to the recipient.</summary>
    public static DocumentStatus Delivered => new("Delivered");

    /// <summary>Delivery has failed.</summary>
    public static DocumentStatus Failed => new("Failed");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

