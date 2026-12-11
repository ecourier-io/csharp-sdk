namespace Ecourier;

/// <summary>A document type that a participant has registered on a network.</summary>
public sealed record ParticipantLookupDocumentTypeData
{
    /// <summary>
    /// The document type identifier the participant has registered, such as
    /// <c>busdox-docid-qns::urn:oasis:names:specification:ubl:schema:xsd:Invoice-2::Invoice##...::2.1</c>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>The kind of document, or <c>Other</c> when eCourier doesn't know it.</summary>
    public required DocumentType Type { get; init; }

    /// <summary>
    /// A readable name for the document type, such as <c>Peppol BIS 3.0</c>, when one can be worked out.
    /// </summary>
    public required string? Name { get; init; }

    /// <summary>The profiles (processes) the participant accepts this document type with.</summary>
    public required IReadOnlyList<ParticipantLookupProfileData> Profiles { get; init; }

    internal static ParticipantLookupDocumentTypeData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Type = json.Value("type", static value => new DocumentType(value)),
        Name = json.OptionalString("name"),
        Profiles = json.Objects("profiles", ParticipantLookupProfileData.Read),
    };
}
