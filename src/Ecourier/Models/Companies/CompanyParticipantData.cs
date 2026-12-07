namespace Ecourier;

/// <summary>A participant registered for a company.</summary>
public sealed record CompanyParticipantData
{
    /// <summary>Unique identifier of the participant.</summary>
    public required string Id { get; init; }

    /// <summary>The scheme and identifier combined into a single ICD-prefixed identifier.</summary>
    public required string FullIdentifier { get; init; }

    /// <summary>The participant identifier scheme.</summary>
    public required IdentifierScheme Scheme { get; init; }

    /// <summary>The ICD code for the scheme, used in Peppol-style actor identifiers.</summary>
    public required string SchemeIcd { get; init; }

    /// <summary>The participant identifier.</summary>
    public required string Identifier { get; init; }

    /// <summary>The channels this participant is registered on.</summary>
    public required IReadOnlyList<Channel> Channels { get; init; }

    internal static CompanyParticipantData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        FullIdentifier = json.String("full_identifier"),
        Scheme = json.Value("scheme", static value => new IdentifierScheme(value)),
        SchemeIcd = json.String("scheme_icd"),
        Identifier = json.String("identifier"),
        Channels = json.Values("channels", static value => new Channel(value)),
    };
}
