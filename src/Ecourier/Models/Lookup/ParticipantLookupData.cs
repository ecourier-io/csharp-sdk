namespace Ecourier;

/// <summary>
/// A participant as found on a network: its business card, when it has one in the network's directory, and the
/// document types and profiles it has registered.
/// </summary>
public sealed record ParticipantLookupData
{
    /// <summary>The channel the participant was looked up on.</summary>
    public required Channel Channel { get; init; }

    /// <summary>Whether the lookup was performed against the live or test network.</summary>
    public required Mode Mode { get; init; }

    /// <summary>
    /// The registered legal name of the participant. Null when it has no business card in the network's directory.
    /// </summary>
    public required string? EntityName { get; init; }

    /// <summary>The country the participant is registered in, when known, as an ISO 3166-1 alpha-2 code.</summary>
    public required string? Country { get; init; }

    /// <summary>
    /// The date the participant was registered, in YYYY-MM-DD format. Null when it has no business card in the
    /// network's directory.
    /// </summary>
    public required string? RegistrationDate { get; init; }

    /// <summary>
    /// The participant's organisation registration number. Null when its business card has none, as Peppol business
    /// cards usually don't, or when it has no business card in the network's directory.
    /// </summary>
    public required string? OrgNo { get; init; }

    /// <summary>
    /// Link to details of the participant: the network's directory or registry, or, for a Peppol participant with no
    /// business card, its SML and SMP registration.
    /// </summary>
    public required string RegistryUrl { get; init; }

    /// <summary>Free-text geographic information, when given.</summary>
    public required string? GeoInfo { get; init; }

    /// <summary>Free-text additional information, when given.</summary>
    public required string? AdditionalInfo { get; init; }

    /// <summary>The addresses of the websites on the participant's business card.</summary>
    public required IReadOnlyList<string> Websites { get; init; }

    /// <summary>The people or departments to contact, as the participant's business card lists them.</summary>
    public required IReadOnlyList<ParticipantLookupContactData> Contacts { get; init; }

    /// <summary>
    /// The document types the participant has registered, each with the profiles it accepts them with.
    /// </summary>
    public required IReadOnlyList<ParticipantLookupDocumentTypeData> DocumentTypes { get; init; }

    internal static ParticipantLookupData Read(ModelReader json) => new()
    {
        Channel = json.Value("channel", static value => new Channel(value)),
        Mode = json.Value("mode", static value => new Mode(value)),
        EntityName = json.OptionalString("entityName"),
        Country = json.OptionalString("country"),
        RegistrationDate = json.OptionalString("registrationDate"),
        OrgNo = json.OptionalString("orgNo"),
        RegistryUrl = json.String("registryUrl"),
        GeoInfo = json.OptionalString("geoInfo"),
        AdditionalInfo = json.OptionalString("additionalInfo"),
        Websites = json.Values("websites", static value => value),
        Contacts = json.Objects("contacts", ParticipantLookupContactData.Read),
        DocumentTypes = json.Objects("documentTypes", ParticipantLookupDocumentTypeData.Read),
    };
}
