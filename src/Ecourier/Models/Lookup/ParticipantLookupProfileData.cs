namespace Ecourier;

/// <summary>A profile (process) that a participant accepts a document type with.</summary>
public sealed record ParticipantLookupProfileData
{
    /// <summary>
    /// The process identifier the participant has registered, such as
    /// <c>urn:fdc:peppol.eu:2017:poacc:billing:01:1.0</c>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>The profile's name, when eCourier recognises it.</summary>
    public required string? Name { get; init; }

    /// <summary>Whether eCourier can send and receive documents with this profile.</summary>
    public required bool Supported { get; init; }

    internal static ParticipantLookupProfileData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.OptionalString("name"),
        Supported = json.Boolean("supported"),
    };
}
