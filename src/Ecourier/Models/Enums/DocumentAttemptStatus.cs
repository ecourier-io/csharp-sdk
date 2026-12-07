namespace Ecourier;

/// <summary>Outcome of a delivery attempt.</summary>
public readonly record struct DocumentAttemptStatus
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public DocumentAttemptStatus(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>The transmission is pending.</summary>
    public static DocumentAttemptStatus Pending => new("Pending");

    /// <summary>The document was successfully transmitted.</summary>
    public static DocumentAttemptStatus Success => new("Success");

    /// <summary>There was a validation error on the receiving access point.</summary>
    public static DocumentAttemptStatus ValidationError => new("ValidationError");

    /// <summary>There was a network error while transmitting the document.</summary>
    public static DocumentAttemptStatus NetworkError => new("NetworkError");

    /// <summary>The recipient participant is not registered on the network.</summary>
    public static DocumentAttemptStatus RecipientNotFound => new("RecipientNotFound");

    /// <summary>The recipient does not support the profile.</summary>
    public static DocumentAttemptStatus ProfileNotSupported => new("ProfileNotSupported");

    /// <summary>The sender participant is not registered for the document type or profile.</summary>
    public static DocumentAttemptStatus SenderProfileNotSupported => new("SenderProfileNotSupported");

    /// <summary>The recipient's access point certificate is expired, revoked or untrusted.</summary>
    public static DocumentAttemptStatus RecipientCertificateInvalid => new("RecipientCertificateInvalid");

    /// <summary>An unknown error occurred while transmitting the document.</summary>
    public static DocumentAttemptStatus UnknownError => new("UnknownError");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

