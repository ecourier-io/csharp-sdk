namespace Ecourier;

/// <summary>
/// All details about a participant. A participant is an address on a channel that can send or receive documents.
/// </summary>
public sealed record ParticipantData
{
    /// <summary>Unique identifier of the participant.</summary>
    public required string Id { get; init; }

    /// <summary>The company this participant is registered for.</summary>
    public required ParticipantCompanyData Company { get; init; }

    /// <summary>The capability set the participant is registered with, or null when it uses the default.</summary>
    public required ParticipantCapabilitySetData? CapabilitySet { get; init; }

    /// <summary>Whether this is a live or test-mode participant.</summary>
    public required Mode Mode { get; init; }

    /// <summary>The participant identifier scheme.</summary>
    public required IdentifierScheme Scheme { get; init; }

    /// <summary>The ICD code for the scheme, used in Peppol-style actor identifiers.</summary>
    public required string SchemeIcd { get; init; }

    /// <summary>The participant identifier.</summary>
    public required string Identifier { get; init; }

    /// <summary>The scheme and identifier combined into a single ICD-prefixed identifier.</summary>
    public required string FullIdentifier { get; init; }

    /// <summary>
    /// Configured channels for this participant. Network registration is asynchronous; inclusion here does not confirm
    /// activation. Check channel status in the portal.
    /// </summary>
    public required IReadOnlyList<Channel> Channels { get; init; }

    /// <summary>When the participant was created, in UTC with whole seconds.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the participant was last updated, in UTC with whole seconds.</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>URL to manage this participant in the eCourier web portal (its company's participants tab).</summary>
    public required string WebUrl { get; init; }

    internal static ParticipantData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Company = json.Object("company", ParticipantCompanyData.Read),
        CapabilitySet = json.OptionalObject("capability_set", ParticipantCapabilitySetData.Read),
        Mode = json.Value("mode", static value => new Mode(value)),
        Scheme = json.Value("scheme", static value => new IdentifierScheme(value)),
        SchemeIcd = json.String("scheme_icd"),
        Identifier = json.String("identifier"),
        FullIdentifier = json.String("full_identifier"),
        Channels = json.Values("channels", static value => new Channel(value)),
        CreatedAt = json.Timestamp("created_at"),
        UpdatedAt = json.Timestamp("updated_at"),
        WebUrl = json.String("web_url"),
    };
}
